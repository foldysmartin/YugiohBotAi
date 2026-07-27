namespace YugiohBot.CardEffects

module internal SpellDraftBuffImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let private faceUpFilteredMonsters (state: GameState) (filter: Filter) =
        let filteredIds =
            filter state
            |> List.map (fun fieldMonster -> fieldMonster.Card.id)
            |> Set.ofList

        BuffBehaviourCore.faceUpMonstersOnField state
        |> List.filter (fun fieldMonster -> Set.contains fieldMonster.Card.id filteredIds)

    let private equippedFilteredMonster (state: GameState) (equipCardId: CardId) (filter: Filter) =
        match GameQueries.equippedToFromGameState state equipCardId with
        | Some monsterCardId ->
            filter state
            |> List.filter (fun fieldMonster -> fieldMonster.Card.id = monsterCardId)
        | None -> []

    let fieldBuffLayer (filter: Filter) (buff: Buff) (card: Card) : Card =
        let innerContinuous = card.continuousEffect

        let reconcile (state: GameState) =
            BuffBehaviourCore.reconcileBuffForTargets
                card.id
                buff
                (fun s -> BuffBehaviourCore.isFaceUpFieldSpellSourceActive s card.id)
                filter
                state

        { card with
            continuousEffect =
                fun state -> BuffBehaviourCore.appendContinuousReconcile reconcile innerContinuous state }

    let equipBuffLayer (filter: Filter) (buff: Buff) (card: Card) : Card =
        let innerContinuous = card.continuousEffect
        let innerTrigger = card.triggerEffect

        let reconcile (state: GameState) =
            BuffBehaviourCore.reconcileBuffForTargets
                card.id
                buff
                (fun s -> BuffBehaviourCore.isActiveEquipSource s card.id)
                (fun s -> equippedFilteredMonster s card.id filter)
                state

        { card with
            canActivate =
                fun state ->
                    card.canActivate state
                    && not (List.isEmpty (faceUpFilteredMonsters state filter))
            continuousEffect =
                fun state -> BuffBehaviourCore.appendContinuousReconcile reconcile innerContinuous state
            triggerEffect =
                fun state event ->
                    match event with
                    | Destroyed cardId when cardId = card.id ->
                        let removalEvents =
                            BuffBehaviourCore.removalEventsForSource card.id (
                                faceUpFilteredMonsters state filter
                                |> BuffBehaviourCore.monstersWithModificationsFrom card.id
                            )

                        innerTrigger state event
                        |> ResolutionHelpers.mergeResolvedEventsBefore removalEvents
                    | Destroyed monsterCardId ->
                        match GameQueries.equippedToFromGameState state card.id with
                        | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                            innerTrigger state event
                            |> ResolutionHelpers.mergeResolvedEventsBefore [
                                ModificationRemoved (monsterCardId, card.id)
                            ]
                        | _ -> innerTrigger state event
                    | Tributed monsterCardId ->
                        match GameQueries.equippedToFromGameState state card.id with
                        | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                            innerTrigger state event
                            |> ResolutionHelpers.mergeResolvedEventsBefore [
                                ModificationRemoved (monsterCardId, card.id)
                            ]
                        | _ -> innerTrigger state event
                    | _ -> innerTrigger state event }
