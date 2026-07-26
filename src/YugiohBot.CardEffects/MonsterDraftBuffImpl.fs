namespace YugiohBot.CardEffects

module internal MonsterDraftBuffImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let monsterBuffLayer (filter: Filter) (buff: Buff) (card: Card) : Card =
        let innerContinuous = card.continuousEffect

        let reconcile (state: GameState) =
            BuffBehaviourCore.reconcileBuffForTargets
                card.id
                buff
                (fun s -> BuffBehaviourCore.isFaceUpMonsterSourceActive s card.id)
                filter
                state

        { card with
            continuousEffect =
                fun state -> BuffBehaviourCore.appendContinuousReconcile reconcile innerContinuous state }
