namespace YugiohBot.CardEffects

module internal MonsterDraftBuffImpl =

    open YugiohBot.Duel

    let monsterBuffLayer (eligible: Eligible) (buff: Buff) (card: Card) : Card =
        let innerContinuous = card.continuousEffect

        let reconcile (state: GameState) =
            BuffBehaviourCore.reconcileBuffForTargets
                card.id
                buff
                (fun s -> BuffBehaviourCore.isFaceUpMonsterSourceActive s card.id)
                (fun s -> BuffBehaviourCore.eligibleMonstersOnField s eligible)
                state

        { card with
            continuousEffect =
                fun state -> BuffBehaviourCore.appendContinuousReconcile reconcile innerContinuous state }
