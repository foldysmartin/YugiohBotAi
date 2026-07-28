namespace YugiohBot.CardEffects

module internal MonsterDraftBuffImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let monsterBuffLayer (filter: Filter) (buff: Buff) (card: Card) : Card =
        let innerContinuous = card.Effects.continuousEffect
        let innerTrigger = card.Effects.triggerEffect

        let reconcile (state: Board.BoardState) =
            BuffBehaviourCore.reconcileBuffForTargets
                card.Data.id
                buff
                (fun s -> BuffBehaviourCore.isFaceUpMonsterSourceActive s card.Data.id)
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
                            | Destroyed cardId
                            | Tributed cardId when cardId = card.Data.id ->
                                let removalEvents =
                                    BuffBehaviourCore.removalEventsForSource card.Data.id (
                                        BuffBehaviourCore.allMonstersOnField state
                                        |> BuffBehaviourCore.monstersWithModificationsFrom card.Data.id
                                    )

                                innerTrigger state event
                                |> ResolutionHelpers.mergeResolvedEventsBefore removalEvents
                            | _ -> innerTrigger state event } }
