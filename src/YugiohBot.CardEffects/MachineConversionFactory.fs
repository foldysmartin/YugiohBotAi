namespace YugiohBot.CardEffects

module internal MachineConversionFactory =

    open YugiohBot.Duel

    let private buffAmount = 300

    let private notAMonster (cardId: CardId) = Error (NotAMonster cardId)

    let private faceUpMachineMonsters (state: GameState) =
        state.Zones
        |> Map.toList
        |> List.collect (fun (_, zones) ->
            zones.MonsterZones
            |> List.choose id
            |> List.filter (fun fieldMonster ->
                match fieldMonster.Position with
                | FaceUpAttack | FaceUpDefense -> true
                | FaceDownDefense -> false)
            |> List.filter (fun fieldMonster ->
                match fieldMonster.Card.info with
                | CardInfo.Monster (_, _, _, _, Machine) -> true
                | _ -> false))

    let private hasEmptySpellTrapZone (state: GameState) =
        GameQueries.emptySpellTrapZoneIndices (GameQueries.playerTurnZones state)
        |> List.isEmpty
        |> not

    let private canActivateEquip (card: Card) (state: GameState) =
        if not (GameQueries.isMainPhase state) then
            false
        elif faceUpMachineMonsters state |> List.isEmpty then
            false
        else
            match GameQueries.findCardLocation state card.id with
            | OnField (player, (SpellTrapZone _ | FieldSpellZone)) when player = GameQueries.playerTurn state ->
                true
            | InHand player when player = GameQueries.playerTurn state -> hasEmptySpellTrapZone state
            | _ -> false

    let private canSetEquip (card: Card) (state: GameState) =
        if not (GameQueries.isMainPhase state) then
            false
        else
            match card.info with
            | CardInfo.Spell (_, Equip) -> hasEmptySpellTrapZone state
            | _ -> false

    let private wasActivatedOnField (state: GameState) (cardId: CardId) =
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

    let machineConversionFactoryCard () : Card =
        let cardRef = ref Unchecked.defaultof<Card>
        let equippedMonsterRef = ref None

        let continueWith (card: Card) (action: GameAction) : Result<ActionResolution, GameError> =
            match action with
            | SelectEquipTarget monsterCardId ->
                equippedMonsterRef := Some monsterCardId

                Ok (
                    ActionResolution.Resolved [
                        Activated card.id
                        Equipped (card.id, monsterCardId)
                        AttackIncreased (monsterCardId, buffAmount)
                        DefenseIncreased (monsterCardId, buffAmount)
                    ]
                )
            | other -> Error (ActionNotAvailable other)

        let activate (_state: GameState) (card: Card) : Result<ActionResolution, GameError> =
            let choices =
                faceUpMachineMonsters _state
                |> List.map (fun fieldMonster -> SelectEquipTarget fieldMonster.Card.id)

            Ok (
                ActionResolution.AwaitingInput (
                    [],
                    choices,
                    continueWith card
                )
            )

        let destroy (state: GameState) (card: Card) : ActionResolution =
            match GameQueries.equippedTo state card.id with
            | Some monsterCardId when wasActivatedOnField state card.id ->
                equippedMonsterRef := None

                ActionResolution.Resolved [
                    AttackDecreased (monsterCardId, buffAmount)
                    DefenseDecreased (monsterCardId, buffAmount)
                    SentToGraveyard card.id
                ]
            | _ -> SpellCards.defaultDestroy state card

        let continuousEffect (event: GameEvent) (card: Card) : ActionResolution =
            match event with
            | SentToGraveyard monsterCardId when !equippedMonsterRef = Some monsterCardId ->
                equippedMonsterRef := None
                ActionResolution.Resolved [ SentToGraveyard card.id ]
            | _ -> ActionResolution.Resolved []

        cardRef :=
            {
                id = System.Guid.NewGuid()
                info = CardInfo.Spell ("Machine Conversion Factory", Equip)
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
                continuousEffect = fun event -> continuousEffect event !cardRef
            }

        !cardRef
