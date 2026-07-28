namespace YugiohBot.CardEffects

module internal SpellDraftBuffImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let private faceUpFilteredMonsters (state: Board.BoardState) (filter: Filter) =
        let filteredIds =
            filter state
            |> List.map (fun fieldMonster -> fieldMonster.Card.id)
            |> Set.ofList

        BuffBehaviourCore.faceUpMonstersOnField state
        |> List.filter (fun fieldMonster -> Set.contains fieldMonster.Card.id filteredIds)

    let private equippedFilteredMonster (state: Board.BoardState) (equipCardId: CardId) (filter: Filter) =
        match BoardQueries.equippedTo state equipCardId with
        | Some monsterCardId ->
            filter state
            |> List.filter (fun fieldMonster -> fieldMonster.Card.id = monsterCardId)
        | None -> []

    let fieldBuffLayer (filter: Filter) (buff: Buff) (card: Card) : Card =
        let innerContinuous = card.Effects.continuousEffect
        let innerTrigger = card.Effects.triggerEffect

        let reconcile (state: Board.BoardState) =
            BuffBehaviourCore.reconcileBuffForTargets
                card.Data.id
                buff
                (fun s -> BuffBehaviourCore.isFaceUpFieldSpellSourceActive s card.Data.id)
                filter
                state

        { card with
            Effects =
                { card.Effects with
                    continuousEffect =
                        fun state -> BuffBehaviourCore.appendContinuousReconcile reconcile innerContinuous state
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
                            | _ -> innerTrigger state event } }

    let equipBuffLayer (filter: Filter) (buff: Buff) (card: Card) : Card =
        let innerContinuous = card.Effects.continuousEffect
        let innerTrigger = card.Effects.triggerEffect

        let reconcile (state: Board.BoardState) =
            BuffBehaviourCore.reconcileBuffForTargets
                card.Data.id
                buff
                (fun s -> BuffBehaviourCore.isActiveEquipSource s card.Data.id)
                (fun s -> equippedFilteredMonster s card.Data.id filter)
                state

        { card with
            Effects =
                { card.Effects with
                    canActivate =
                        fun state ->
                            card.Effects.canActivate state
                            && not (List.isEmpty (faceUpFilteredMonsters state filter))
                    continuousEffect =
                        fun state -> BuffBehaviourCore.appendContinuousReconcile reconcile innerContinuous state
                    triggerEffect =
                        fun state event ->
                            match event with
                            | Destroyed cardId when cardId = card.Data.id ->
                                let removalEvents =
                                    BuffBehaviourCore.removalEventsForSource card.Data.id (
                                        faceUpFilteredMonsters state filter
                                        |> BuffBehaviourCore.monstersWithModificationsFrom card.Data.id
                                    )

                                innerTrigger state event
                                |> ResolutionHelpers.mergeResolvedEventsBefore removalEvents
                            | Destroyed monsterCardId ->
                                match BoardQueries.equippedTo state card.Data.id with
                                | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                                    // Monster already left; source modifications left with it.
                                    innerTrigger state event
                                | _ -> innerTrigger state event
                            | Tributed monsterCardId ->
                                match BoardQueries.equippedTo state card.Data.id with
                                | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                                    innerTrigger state event
                                | _ -> innerTrigger state event
                            | _ -> innerTrigger state event } }
