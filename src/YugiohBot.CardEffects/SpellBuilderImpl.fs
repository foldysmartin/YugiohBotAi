namespace YugiohBot.CardEffects

module internal SpellBuilderImpl =

    open YugiohBot.Duel

    let private emptyDraft name : StatDraft = {
        name = name
        eligible = fun _ -> false
        attackIncrease = 0
        defenseIncrease = 0
        attackDecrease = 0
        defenseDecrease = 0
    }

    let private statModifiers (draft: StatDraft) =
        draft.attackIncrease, draft.defenseIncrease, draft.attackDecrease, draft.defenseDecrease

    let private eligibleMonstersOnField (state: GameState) (eligible: FieldMonster -> bool) =
        state.Zones
        |> Map.toList
        |> List.collect (fun (_, zones) ->
            zones.MonsterZones |> List.choose id |> List.filter eligible)

    let private statModificationEvents
        (sourceCard: CardId)
        (attackIncrease, defenseIncrease, attackDecrease, defenseDecrease)
        (monsters: FieldMonster list)
        =
        monsters
        |> List.collect (fun fieldMonster ->
            let monsterId = fieldMonster.Card.id

            [
                if attackIncrease > 0 then
                    ModificationApplied (monsterId, AttackIncrease (attackIncrease, sourceCard))
                if attackDecrease > 0 then
                    ModificationApplied (monsterId, AttackDecrease (attackDecrease, sourceCard))
                if defenseIncrease > 0 then
                    ModificationApplied (monsterId, DefenseIncrease (defenseIncrease, sourceCard))
                if defenseDecrease > 0 then
                    ModificationApplied (monsterId, DefenseDecrease (defenseDecrease, sourceCard))
            ])

    let private statRemovalEvents (sourceCard: CardId) (monsters: FieldMonster list) =
        monsters |> List.map (fun fieldMonster -> ModificationRemoved (fieldMonster.Card.id, sourceCard))

    let private wasActivatedOnField (state: GameState) (cardId: CardId) =
        match GameQueries.findCardLocation state cardId with
        | OnField (player, FieldSpellZone) ->
            match state.Zones.[player].FieldZone with
            | Some { Position = FaceUp; SetOnTurn = None } -> true
            | _ -> false
        | _ -> false

    let private wasEquipActivatedOnField (state: GameState) (cardId: CardId) =
        match GameQueries.findCardLocation state cardId with
        | OnField (player, SpellTrapZone zoneIndex) ->
            match state.Zones.[player].SpellTrapZones.[zoneIndex] with
            | Some { Position = FaceUp; SetOnTurn = None } -> true
            | _ -> false
        | OnField (player, FieldSpellZone) ->
            match state.Zones.[player].FieldZone with
            | Some { Position = FaceUp; SetOnTurn = None } -> true
            | _ -> false
        | _ -> false

    let private fieldMonsterFromEvent (state: GameState) (event: GameEvent) =
        match event with
        | Summoned (monsterId, _) | FlipSummoned monsterId | Flipped monsterId ->
            GameQueries.findFieldMonsterByCardId state monsterId
            |> Option.map (fun (_, _, fieldMonster) -> fieldMonster)
        | _ -> None

    let private buildField (draft: StatDraft) : Card =
        let modifiers = statModifiers draft

        let activate (state: GameState) (card: Card) : Result<ActionResolution, GameError> =
            let statEvents =
                statModificationEvents card.id modifiers (eligibleMonstersOnField state draft.eligible)

            Ok (ActionResolution.Resolved (Activated card.id :: statEvents))

        let destroy (state: GameState) (card: Card) : ActionResolution =
            let statEvents =
                if wasActivatedOnField state card.id then
                    statRemovalEvents card.id (eligibleMonstersOnField state draft.eligible)
                else
                    []

            ActionResolution.Resolved (SentToGraveyard card.id :: statEvents)

        let continuousEffect (state: GameState) (event: GameEvent) (card: Card) : ActionResolution =
            match fieldMonsterFromEvent state event with
            | Some fieldMonster when draft.eligible fieldMonster ->
                ActionResolution.Resolved (statModificationEvents card.id modifiers [ fieldMonster ])
            | _ -> ActionResolution.Resolved []

        SpellCards.fieldSpellCard draft.name activate destroy continuousEffect

    let private faceUpEligibleMonsters (state: GameState) (eligible: FieldMonster -> bool) =
        eligibleMonstersOnField state (fun fieldMonster ->
            FiltersImpl.faceUp fieldMonster && eligible fieldMonster)

    let private hasEmptySpellTrapZone (state: GameState) =
        GameQueries.emptySpellTrapZoneIndices (GameQueries.playerTurnZones state)
        |> List.isEmpty
        |> not

    let private buildEquip (draft: StatDraft) : Card =
        let modifiers = statModifiers draft
        let notAMonster (cardId: CardId) = Error (NotAMonster cardId)

        let canActivateEquip (card: Card) (state: GameState) =
            if not (GameQueries.isMainPhase state) then
                false
            elif faceUpEligibleMonsters state draft.eligible |> List.isEmpty then
                false
            else
                match GameQueries.findCardLocation state card.id with
                | OnField (player, (SpellTrapZone _ | FieldSpellZone)) when player = GameQueries.playerTurn state ->
                    true
                | InHand player when player = GameQueries.playerTurn state -> hasEmptySpellTrapZone state
                | _ -> false

        let canSetEquip (card: Card) (state: GameState) =
            if not (GameQueries.isMainPhase state) then
                false
            else
                match card.info with
                | CardInfo.Spell (_, SpellType.Equip) -> hasEmptySpellTrapZone state
                | _ -> false

        let cardRef = ref Unchecked.defaultof<Card>

        let continueWith (activationState: GameState) (card: Card) (action: GameAction) : Result<ActionResolution, GameError> =
            let isValidTarget (monsterCardId: CardId) =
                match GameQueries.findFieldMonsterByCardId activationState monsterCardId with
                | Some (_, _, fieldMonster) ->
                    FiltersImpl.faceUp fieldMonster && draft.eligible fieldMonster
                | None -> false

            match action with
            | SelectEquipTarget monsterCardId when isValidTarget monsterCardId ->
                let equippedMonster =
                    GameQueries.findFieldMonsterByCardId activationState monsterCardId
                    |> Option.get
                    |> fun (_, _, fieldMonster) -> fieldMonster

                Ok (
                    ActionResolution.Resolved (
                        Activated card.id
                        :: Equipped (card.id, monsterCardId)
                        :: statModificationEvents card.id modifiers [ equippedMonster ]
                    )
                )
            | SelectEquipTarget monsterCardId -> Error (InvalidEquipTarget monsterCardId)
            | other -> Error (ActionNotAvailable other)

        let activate (state: GameState) (card: Card) : Result<ActionResolution, GameError> =
            let choices =
                faceUpEligibleMonsters state draft.eligible
                |> List.map (fun fieldMonster -> SelectEquipTarget fieldMonster.Card.id)

            Ok (
                ActionResolution.AwaitingInput (
                    [],
                    choices,
                    continueWith state card
                )
            )

        let destroy (state: GameState) (card: Card) : ActionResolution =
            match GameQueries.equippedTo state card.id with
            | Some monsterCardId when wasEquipActivatedOnField state card.id ->
                match GameQueries.findFieldMonsterByCardId state monsterCardId with
                | Some (_, _, fieldMonster) ->
                    ActionResolution.Resolved (
                        statRemovalEvents card.id [ fieldMonster ] @ [ SentToGraveyard card.id ]
                    )
                | None -> SpellCards.defaultDestroy state card
            | _ -> SpellCards.defaultDestroy state card

        let continuousEffect (state: GameState) (event: GameEvent) (card: Card) : ActionResolution =
            match event with
            | SentToGraveyard monsterCardId ->
                match GameQueries.equippedTo state card.id with
                | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                    ActionResolution.Resolved [
                        ModificationRemoved (monsterCardId, card.id)
                        SentToGraveyard card.id
                    ]
                | _ -> ActionResolution.Resolved []
            | _ -> ActionResolution.Resolved []

        cardRef :=
            {
                id = System.Guid.NewGuid()
                info = CardInfo.Spell (draft.name, SpellType.Equip)
                canNormalSummon = fun _ -> false
                canNormalSet = fun _ -> false
                canFlipSummon = fun _ -> false
                canChangePosition = fun _ -> false
                canAttack = fun _ -> false
                canActivate = fun state -> canActivateEquip !cardRef state
                canSetSpellTrap = fun state -> canSetEquip !cardRef state
                normalSummon = fun _ -> notAMonster (!cardRef).id
                normalSet = fun _ -> notAMonster (!cardRef).id
                flipSummon = fun _ -> notAMonster (!cardRef).id
                changePosition = fun _ -> notAMonster (!cardRef).id
                resolveFlip = fun _ -> Ok (ActionResolution.Resolved [])
                activate = fun state -> activate state !cardRef
                destroy = fun state -> destroy state !cardRef
                continuousEffect = fun state event -> continuousEffect state event !cardRef
            }

        !cardRef

    let field name = FieldSpell (emptyDraft name)

    let equip name = EquipSpell (emptyDraft name)

    let eligible predicate draft =
        match draft with
        | FieldSpell statDraft -> FieldSpell { statDraft with eligible = predicate }
        | EquipSpell statDraft -> EquipSpell { statDraft with eligible = predicate }

    let increaseAttack amount draft =
        match draft with
        | FieldSpell statDraft -> FieldSpell { statDraft with attackIncrease = statDraft.attackIncrease + amount }
        | EquipSpell statDraft -> EquipSpell { statDraft with attackIncrease = statDraft.attackIncrease + amount }

    let increaseDefense amount draft =
        match draft with
        | FieldSpell statDraft -> FieldSpell { statDraft with defenseIncrease = statDraft.defenseIncrease + amount }
        | EquipSpell statDraft -> EquipSpell { statDraft with defenseIncrease = statDraft.defenseIncrease + amount }

    let decreaseAttack amount draft =
        match draft with
        | FieldSpell statDraft -> FieldSpell { statDraft with attackDecrease = statDraft.attackDecrease + amount }
        | EquipSpell statDraft -> EquipSpell { statDraft with attackDecrease = statDraft.attackDecrease + amount }

    let decreaseDefense amount draft =
        match draft with
        | FieldSpell statDraft -> FieldSpell { statDraft with defenseDecrease = statDraft.defenseDecrease + amount }
        | EquipSpell statDraft -> EquipSpell { statDraft with defenseDecrease = statDraft.defenseDecrease + amount }

    let build draft =
        match draft with
        | FieldSpell statDraft -> buildField statDraft
        | EquipSpell statDraft -> buildEquip statDraft
