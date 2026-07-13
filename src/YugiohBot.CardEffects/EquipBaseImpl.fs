namespace YugiohBot.CardEffects

module internal EquipBaseImpl =

    open YugiohBot.Duel

    let createEquipSpell
        (name: string)
        (eligible: FieldMonster -> bool)
        (attackIncrease: int)
        (defenseIncrease: int)
        (attackDecrease: int)
        (defenseDecrease: int)
        : Card =
        let notAMonster (cardId: CardId) = Error (NotAMonster cardId)

        let statModificationEvents (sourceCard: CardId) (monsters: FieldMonster list) =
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

        let statRemovalEvents (sourceCard: CardId) (monsters: FieldMonster list) =
            monsters |> List.map (fun fieldMonster -> ModificationRemoved (fieldMonster.Card.id, sourceCard))

        let eligibleMonstersOnField (state: GameState) =
            state.Zones
            |> Map.toList
            |> List.collect (fun (_, zones) ->
                zones.MonsterZones |> List.choose id |> List.filter eligible)

        let faceUpEligibleMonsters (state: GameState) =
            eligibleMonstersOnField state
            |> List.filter FiltersImpl.faceUp

        let hasEmptySpellTrapZone (state: GameState) =
            GameQueries.emptySpellTrapZoneIndices (GameQueries.playerTurnZones state)
            |> List.isEmpty
            |> not

        let canActivateEquip (card: Card) (state: GameState) =
            if not (GameQueries.isMainPhase state) then
                false
            elif faceUpEligibleMonsters state |> List.isEmpty then
                false
            else
                match GameQueries.findCardLocation state card.id with
                | OnField (player, (FieldZone.SpellTrapZone _ | FieldSpellZone)) when player = GameQueries.playerTurn state ->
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
                    FiltersImpl.faceUp fieldMonster && eligible fieldMonster
                | None -> false

            match action with
            | SelectTarget (Target.Card monsterCardId) when isValidTarget monsterCardId ->
                let equippedMonster =
                    GameQueries.findFieldMonsterByCardId activationState monsterCardId
                    |> Option.get
                    |> fun (_, _, fieldMonster) -> fieldMonster

                Ok (
                    ActionResolution.Resolved (
                        Activated card.id
                        :: Equipped (card.id, monsterCardId)
                        :: statModificationEvents card.id [ equippedMonster ]
                    )
                )
            | SelectTarget (Target.Card monsterCardId) -> Error (InvalidSelectTarget (Target.Card monsterCardId))
            | other -> Error (ActionNotAvailable other)

        let activate (state: GameState) (card: Card) : Result<ActionResolution, GameError> =
            let choices =
                faceUpEligibleMonsters state
                |> List.map (fun fieldMonster -> SelectTarget (Target.Card fieldMonster.Card.id))

            Ok (
                ActionResolution.AwaitingInput (
                    [],
                    choices,
                    continueWith state card
                )
            )

        let modificationSource = function
            | AttackIncrease (_, source)
            | AttackDecrease (_, source)
            | DefenseIncrease (_, source)
            | DefenseDecrease (_, source)
            | SwapAttackAndDefense source -> source

        let monstersWithModificationsFrom (state: GameState) (sourceCardId: CardId) (monsters: FieldMonster list) =
            monsters
            |> List.filter (fun fieldMonster ->
                fieldMonster.Modifications
                |> List.exists (fun modification -> modificationSource modification = sourceCardId))

        let onDestroyed (state: GameState) (card: Card) : ActionResolution =
            let monstersWithEquipMods = monstersWithModificationsFrom state card.id (eligibleMonstersOnField state)

            if List.isEmpty monstersWithEquipMods then
                SpellCards.defaultOnDestroyed state card
            else
                ActionResolution.Resolved (statRemovalEvents card.id monstersWithEquipMods)

        let continuousEffect (state: GameState) (event: GameEvent) (card: Card) : ActionResolution =
            match event with
            | Destroyed monsterCardId ->
                match GameQueries.equippedTo state card.id with
                | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                    ActionResolution.Resolved [
                        ModificationRemoved (monsterCardId, card.id)
                        Destroyed card.id
                    ]
                | _ -> ActionResolution.Resolved []
            | _ -> ActionResolution.Resolved []

        cardRef :=
            {
                id = System.Guid.NewGuid()
                info = CardInfo.Spell (name, SpellType.Equip)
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
                resolveChangeToAttack = fun _ -> Ok (ActionResolution.Resolved [])
                resolveChangeToDefense = fun _ -> Ok (ActionResolution.Resolved [])
                activate = fun state -> activate state !cardRef
                onDestroyed = fun state -> onDestroyed state !cardRef
                onTributed = fun state -> SpellCards.defaultOnTributed state !cardRef
                continuousEffect = fun state event -> continuousEffect state event !cardRef
            }

        !cardRef

    let createBaseEquipSpell (name: string) : Card =
        createEquipSpell name (fun _ -> true) 0 0 0 0
