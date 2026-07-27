namespace YugiohBot.CardEffects

module internal MonsterDraftHandEquipImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let private hasEmptySpellTrapZone (state: Board.BoardState) =
        BoardQueries.emptySpellTrapZoneIndices (BoardQueries.playerTurnZones state)
        |> List.isEmpty
        |> not

    let private canActivateHandEquip (card: Card) (filter: Filter) (state: Board.BoardState) =
        if not (BoardQueries.isMainPhase state) then
            false
        elif List.isEmpty (filter state) then
            false
        else
            match BoardQueries.findCardLocation state card.Data.id with
            | Some (BoardQueries.InHand player) when player = BoardQueries.playerTurn state -> hasEmptySpellTrapZone state
            | _ -> false

    let private isValidEquipTarget (filter: Filter) (state: Board.BoardState) (monsterCardId: CardId) =
        filter state
        |> List.exists (fun fieldMonster -> fieldMonster.Card.id = monsterCardId)

    let private continueWith
        (activationState: Board.BoardState)
        (card: Card)
        (filter: Filter)
        (action: GameAction)
        : Result<ActionResolution, GameError> =
        match action with
        | SelectTarget (Target.Card monsterCardId) when isValidEquipTarget filter activationState monsterCardId ->
            Ok (ActionResolution.Resolvable (fun _ -> [ Equipped (card.Data.id, monsterCardId) ]))
        | SelectTarget (Target.Card monsterCardId) -> Error (InvalidSelectTarget (Target.Card monsterCardId))
        | other -> Error (ActionNotAvailable other)

    let private activateTrigger (state: Board.BoardState) (card: Card) (filter: Filter) : ActionResolution =
        let choices =
            filter state
            |> List.map (fun fieldMonster -> SelectTarget (Target.Card fieldMonster.Card.id))

        ActionResolution.AwaitingInput (choices, continueWith state card filter)

    let private onDestroyedTrigger (state: Board.BoardState) (card: Card) : ActionResolution =
        let monstersWithMods =
            BuffBehaviourCore.allMonstersOnField state
            |> BuffBehaviourCore.monstersWithModificationsFrom card.Data.id

        if List.isEmpty monstersWithMods then
            ActionResolution.Resolvable (fun _ -> [])
        else
            ActionResolution.Resolvable (fun _ -> (BuffBehaviourCore.removalEventsForSource card.Data.id monstersWithMods))

    let handEquipLayer (filter: Filter) (card: Card) : Card =
        let innerTrigger = card.Effects.triggerEffect

        let handEquipTrigger (state: Board.BoardState) (event: Event) : ActionResolution =
            match event with
            | Activated (cardId, _, _) when cardId = card.Data.id -> activateTrigger state card filter
            | Destroyed cardId when cardId = card.Data.id ->
                match onDestroyedTrigger state card with
                | ActionResolution.Resolvable resolve ->
                    let removalEvents = resolve state

                    innerTrigger state event
                    |> ResolutionHelpers.mergeResolvedEventsBefore removalEvents
                | other -> other
            | Destroyed monsterCardId ->
                match BoardQueries.equippedTo state card.Data.id with
                | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                    innerTrigger state event
                    |> ResolutionHelpers.mergeResolvedEventsBefore [
                        ModificationRemoved (monsterCardId, card.Data.id)
                        Destroyed card.Data.id
                    ]
                | _ -> innerTrigger state event
            | Tributed monsterCardId ->
                match BoardQueries.equippedTo state card.Data.id with
                | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                    innerTrigger state event
                    |> ResolutionHelpers.mergeResolvedEventsBefore [
                        ModificationRemoved (monsterCardId, card.Data.id)
                        Destroyed card.Data.id
                    ]
                | _ -> innerTrigger state event
            | _ -> innerTrigger state event

        { card with
            Effects =
                { card.Effects with
                    canActivate = fun state -> canActivateHandEquip card filter state
                    triggerEffect = handEquipTrigger } }

    let private printedAttackDefense (card: Card) =
        match card.Data.info with
        | CardInfo.Monster (_, attack, defense, _, _, _) -> attack, defense
        | CardInfo.Spell _ | CardInfo.Trap _ -> 0, 0

    let private hasOriginalAttackDefenseFromSource (sourceCardId: CardId) (fieldMonster: Board.FieldMonster) =
        fieldMonster.Modifications
        |> List.exists (function
            | OriginalAttackDefense (_, _, source) when source = sourceCardId -> true
            | _ -> false)

    let private equippedMonsterTargets (state: Board.BoardState) (equipCardId: CardId) =
        match BoardQueries.equippedTo state equipCardId with
        | Some monsterCardId ->
            BuffBehaviourCore.allMonstersOnField state
            |> List.filter (fun fieldMonster -> fieldMonster.Card.id = monsterCardId)
        | None -> []

    let private reconcileOriginalAttackDefense (card: Card) (state: Board.BoardState) : Event list =
        let attack, defense = printedAttackDefense card
        let sourceCardId = card.Data.id
        let allMonsters = BuffBehaviourCore.allMonstersOnField state
        let active = BuffBehaviourCore.isActiveEquipSource state sourceCardId

        let desiredTargets =
            if active then equippedMonsterTargets state sourceCardId else []

        let desiredIds =
            desiredTargets |> List.map (fun fieldMonster -> fieldMonster.Card.id) |> Set.ofList

        let applyEvents =
            desiredTargets
            |> List.choose (fun fieldMonster ->
                if hasOriginalAttackDefenseFromSource sourceCardId fieldMonster then
                    None
                else
                    Some (
                        ModificationApplied (
                            fieldMonster.Card.id,
                            OriginalAttackDefense (attack, defense, sourceCardId)
                        )
                    ))

        let removeEvents =
            if not active then
                BuffBehaviourCore.removalEventsForSource sourceCardId allMonsters
            else
                allMonsters
                |> List.choose (fun fieldMonster ->
                    if
                        not (Set.contains fieldMonster.Card.id desiredIds)
                        && hasOriginalAttackDefenseFromSource sourceCardId fieldMonster
                    then
                        Some (ModificationRemoved (fieldMonster.Card.id, sourceCardId))
                    else
                        None)

        removeEvents @ applyEvents
        |> List.tryHead
        |> Option.toList

    let originalAttackDefenseWhileEquippedLayer (card: Card) : Card =
        let innerContinuous = card.Effects.continuousEffect
        let innerTrigger = card.Effects.triggerEffect

        { card with
            Effects =
                { card.Effects with
                    continuousEffect =
                        fun state ->
                            BuffBehaviourCore.appendContinuousReconcile
                                (reconcileOriginalAttackDefense card)
                                innerContinuous
                                state
                    triggerEffect =
                        fun state event ->
                            match event with
                            | Destroyed cardId when cardId = card.Data.id ->
                                let removalEvents =
                                    BuffBehaviourCore.removalEventsForSource card.Data.id (
                                        BuffBehaviourCore.allMonstersOnField state
                                        |> BuffBehaviourCore.monstersWithModificationsFrom card.Data.id
                                    )

                                innerTrigger state event
                                |> ResolutionHelpers.mergeResolvedEventsBefore removalEvents
                            | Destroyed monsterCardId ->
                                match BoardQueries.equippedTo state card.Data.id with
                                | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                                    innerTrigger state event
                                    |> ResolutionHelpers.mergeResolvedEventsBefore [
                                        ModificationRemoved (monsterCardId, card.Data.id)
                                    ]
                                | _ -> innerTrigger state event
                            | Tributed monsterCardId ->
                                match BoardQueries.equippedTo state card.Data.id with
                                | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                                    innerTrigger state event
                                    |> ResolutionHelpers.mergeResolvedEventsBefore [
                                        ModificationRemoved (monsterCardId, card.Data.id)
                                    ]
                                | _ -> innerTrigger state event
                            | _ -> innerTrigger state event } }
