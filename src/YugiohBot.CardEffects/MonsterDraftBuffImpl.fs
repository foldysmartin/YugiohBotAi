namespace YugiohBot.CardEffects

module internal MonsterDraftBuffImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let monsterBuffLayer (filter: Filter) (buff: Buff) (card: Card) : Card =
        let innerContinuous = card.Effects.continuousEffect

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
                        fun state -> BuffBehaviourCore.appendContinuousReconcile reconcile innerContinuous state } }
