namespace YugiohBot.CardEffects

module internal EquipBaseImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let createBaseEquipSpell (name: string) : Card =
        let faceUpEligibleMonsters (state: GameState) =
            BuffBehaviourCore.faceUpMonstersOnField state

        let hasEmptySpellTrapZone (state: GameState) =
            GameQueries.emptySpellTrapZoneIndices (GameQueries.playerTurnZonesFromGameState state)
            |> List.isEmpty
            |> not

        let canActivateEquip (card: Card) (state: GameState) =
            match state.PendingResolution with
            | Some (FastActionWindow _) -> false
            | Some (CardInput _)
            | None ->
                if not state.Chain.IsEmpty then
                    false
                elif not (GameQueries.isMainPhaseFromGameState state) then
                    false
                elif faceUpEligibleMonsters state |> List.isEmpty then
                    false
                else
                    match GameQueries.findCardLocationFromGameState state card.id with
                    | OnField (player, (FieldZone.SpellTrapZone _ | FieldSpellZone)) when player = GameQueries.playerTurnFromGameState state ->
                        true
                    | InHand player when player = GameQueries.playerTurnFromGameState state -> hasEmptySpellTrapZone state
                    | _ -> false

        let canSetEquip (card: Card) (state: GameState) =
            if not (GameQueries.isMainPhaseFromGameState state) then
                false
            else
                match card.info with
                | CardInfo.Spell (_, SpellType.Equip) -> hasEmptySpellTrapZone state
                | _ -> false

        let continueWith (activationState: GameState) (card: Card) (action: GameAction) : Result<ActionResolution, GameError> =
            let isValidTarget (monsterCardId: CardId) =
                match GameQueries.findFieldMonsterByCardIdFromGameState activationState monsterCardId with
                | Some (_, _, fieldMonster) -> FiltersImpl.isFaceUp fieldMonster
                | None -> false

            match action with
            | SelectTarget (Target.Card monsterCardId) when isValidTarget monsterCardId ->
                Ok (
                    ActionResolution.Resolvable (fun _ -> [
                        Equipped (card.id, monsterCardId)
                    ])
                )
            | SelectTarget (Target.Card monsterCardId) -> Error (InvalidSelectTarget (Target.Card monsterCardId))
            | other -> Error (ActionNotAvailable other)

        let activateTrigger (state: GameState) (card: Card) : ActionResolution =
            let choices =
                faceUpEligibleMonsters state
                |> List.map (fun fieldMonster -> SelectTarget (Target.Card fieldMonster.Card.id))

            ActionResolution.AwaitingInput (
                choices,
                continueWith state card
            )

        let onDestroyedTrigger (state: GameState) (card: Card) : ActionResolution =
            let monstersWithEquipMods =
                BuffBehaviourCore.allMonstersOnField state
                |> BuffBehaviourCore.monstersWithModificationsFrom card.id

            if List.isEmpty monstersWithEquipMods then
                ActionResolution.Resolvable (fun _ -> [])
            else
                ActionResolution.Resolvable (fun _ -> (
                    BuffBehaviourCore.removalEventsForSource card.id monstersWithEquipMods
                ))

        let equipContinuousEffect (state: GameState) (card: Card) : ActionResolution =
            ActionResolution.Resolvable (fun _ -> [])

        let equipTriggerEffect (state: GameState) (event: GameEvent) (card: Card) : ActionResolution =
            match event with
            | Activated cardId when cardId = card.id -> activateTrigger state card
            | Destroyed cardId when cardId = card.id -> onDestroyedTrigger state card
            | Destroyed monsterCardId ->
                match GameQueries.equippedToFromGameState state card.id with
                | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                    ActionResolution.Resolvable (fun _ -> [
                        ModificationRemoved (monsterCardId, card.id)
                        Destroyed card.id
                    ])
                | _ -> ActionResolution.Resolvable (fun _ -> [])
            | Tributed monsterCardId ->
                match GameQueries.equippedToFromGameState state card.id with
                | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                    ActionResolution.Resolvable (fun _ -> [
                        ModificationRemoved (monsterCardId, card.id)
                        Destroyed card.id
                    ])
                | _ -> ActionResolution.Resolvable (fun _ -> [])
            | _ -> ActionResolution.Resolvable (fun _ -> [])

        CardSelfRef.build (fun self ->
            {
                id = System.Guid.NewGuid()
                info = CardInfo.Spell (name, SpellType.Equip)
                canNormalSummon = fun _ -> false
                canSet = fun state -> canSetEquip (self ()) state
                canAttack = fun _ -> false
                canActivate = fun state -> canActivateEquip (self ()) state
                canSpecialSummon = fun _ -> false
                specialSummonTributes = fun _ -> []
                triggerEffect = fun state event -> equipTriggerEffect state event (self ())
                continuousEffect = fun state -> equipContinuousEffect state (self ())
            }
        )
