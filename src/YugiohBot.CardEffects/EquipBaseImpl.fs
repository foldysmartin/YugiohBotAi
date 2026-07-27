namespace YugiohBot.CardEffects

module internal EquipBaseImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let createBaseEquipSpell (name: string) : Card =
        let faceUpEligibleMonsters (state: Board.BoardState) =
            BuffBehaviourCore.faceUpMonstersOnField state

        let hasEmptySpellTrapZone (state: Board.BoardState) =
            BoardQueries.emptySpellTrapZoneIndices (BoardQueries.playerTurnZones state)
            |> List.isEmpty
            |> not

        let canActivateEquip (card: Card) (state: Board.BoardState) =
            if not (List.isEmpty state.Chain) then
                false
            elif not (BoardQueries.isMainPhase state) then
                false
            elif faceUpEligibleMonsters state |> List.isEmpty then
                false
            else
                match BoardQueries.findCardLocation state card.Data.id with
                | Some (BoardQueries.OnField (player, (FieldZone.SpellTrapZone _ | FieldSpellZone))) when player = BoardQueries.playerTurn state ->
                    true
                | Some (BoardQueries.InHand player) when player = BoardQueries.playerTurn state -> hasEmptySpellTrapZone state
                | _ -> false

        let canSetEquip (card: Card) (state: Board.BoardState) =
            if not (BoardQueries.isMainPhase state) then
                false
            else
                match card.Data.info with
                | CardInfo.Spell (_, SpellType.Equip) -> hasEmptySpellTrapZone state
                | _ -> false

        let continueWith (activationState: Board.BoardState) (card: Card) (action: GameAction) : Result<ActionResolution, GameError> =
            let isValidTarget (monsterCardId: CardId) =
                match BoardQueries.findFieldMonsterByCardId activationState monsterCardId with
                | Some (_, _, fieldMonster) -> FiltersImpl.isFaceUp fieldMonster
                | None -> false

            match action with
            | SelectTarget (Target.Card monsterCardId) when isValidTarget monsterCardId ->
                Ok (
                    ActionResolution.Resolvable (fun _ -> [
                        Equipped (card.Data.id, monsterCardId)
                    ])
                )
            | SelectTarget (Target.Card monsterCardId) -> Error (InvalidSelectTarget (Target.Card monsterCardId))
            | other -> Error (ActionNotAvailable other)

        let activateTrigger (state: Board.BoardState) (card: Card) : ActionResolution =
            let choices =
                faceUpEligibleMonsters state
                |> List.map (fun fieldMonster -> SelectTarget (Target.Card fieldMonster.Card.id))

            ActionResolution.AwaitingInput (
                choices,
                continueWith state card
            )

        let onDestroyedTrigger (state: Board.BoardState) (card: Card) : ActionResolution =
            let monstersWithEquipMods =
                BuffBehaviourCore.allMonstersOnField state
                |> BuffBehaviourCore.monstersWithModificationsFrom card.Data.id

            if List.isEmpty monstersWithEquipMods then
                ActionResolution.Resolvable (fun _ -> [])
            else
                ActionResolution.Resolvable (fun _ -> (
                    BuffBehaviourCore.removalEventsForSource card.Data.id monstersWithEquipMods
                ))

        let equipContinuousEffect (state: Board.BoardState) (card: Card) : ActionResolution =
            ActionResolution.Resolvable (fun _ -> [])

        let equipTriggerEffect (state: Board.BoardState) (event: Event) (card: Card) : ActionResolution =
            match event with
            | Activated (cardId, _, _) when cardId = card.Data.id -> activateTrigger state card
            | Destroyed cardId when cardId = card.Data.id -> onDestroyedTrigger state card
            | Destroyed monsterCardId ->
                match BoardQueries.equippedTo state card.Data.id with
                | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                    ActionResolution.Resolvable (fun _ -> [
                        ModificationRemoved (monsterCardId, card.Data.id)
                        Destroyed card.Data.id
                    ])
                | _ -> ActionResolution.Resolvable (fun _ -> [])
            | Tributed monsterCardId ->
                match BoardQueries.equippedTo state card.Data.id with
                | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                    ActionResolution.Resolvable (fun _ -> [
                        ModificationRemoved (monsterCardId, card.Data.id)
                        Destroyed card.Data.id
                    ])
                | _ -> ActionResolution.Resolvable (fun _ -> [])
            | _ -> ActionResolution.Resolvable (fun _ -> [])

        CardSelfRef.build (fun self ->
            {
                Data =
                    {
                        id = System.Guid.NewGuid()
                        info = CardInfo.Spell (name, SpellType.Equip)
                    }
                Effects =
                    {
                        canNormalSummon = fun _ -> false
                        canSet = fun state -> canSetEquip (self ()) state
                        canAttack = fun _ -> false
                        canActivate = fun state -> canActivateEquip (self ()) state
                        canSpecialSummon = fun _ -> false
                        specialSummonTributes = fun _ -> []
                        triggerEffect = fun state event -> equipTriggerEffect state event (self ())
                        continuousEffect = fun state -> equipContinuousEffect state (self ())
                    }
            }
        )
