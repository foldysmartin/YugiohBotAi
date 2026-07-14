namespace YugiohBot.CardEffects

module internal SpellDraftBuffImpl =

    open YugiohBot.Duel

    let private faceUpEligibleMonsters (state: GameState) (eligible: Eligible) =
        BuffBehaviourCore.faceUpMonstersOnField state |> List.filter eligible

    let private equippedEligibleMonster (state: GameState) (equipCardId: CardId) (eligible: Eligible) =
        match GameQueries.equippedTo state equipCardId with
        | Some monsterCardId ->
            match GameQueries.findFieldMonsterByCardId state monsterCardId with
            | Some (_, _, fieldMonster) when eligible fieldMonster -> [ fieldMonster ]
            | _ -> []
        | None -> []

    let fieldBuffLayer (eligible: Eligible) (buff: Buff) (card: Card) : Card =
        let innerContinuous = card.continuousEffect

        let reconcile (state: GameState) =
            BuffBehaviourCore.reconcileBuffForTargets
                card.id
                buff
                (fun s -> BuffBehaviourCore.isFaceUpFieldSpellSourceActive s card.id)
                (fun s -> BuffBehaviourCore.eligibleMonstersOnField s eligible)
                state

        { card with
            continuousEffect =
                fun state -> BuffBehaviourCore.appendContinuousReconcile reconcile innerContinuous state }

    let equipBuffLayer (eligible: Eligible) (buff: Buff) (card: Card) : Card =
        let innerContinuous = card.continuousEffect
        let innerTrigger = card.triggerEffect

        let reconcile (state: GameState) =
            BuffBehaviourCore.reconcileBuffForTargets
                card.id
                buff
                (fun s -> BuffBehaviourCore.isActiveEquipSource s card.id)
                (fun s -> equippedEligibleMonster s card.id eligible)
                state

        { card with
            canActivate =
                fun state ->
                    card.canActivate state
                    && not (List.isEmpty (faceUpEligibleMonsters state eligible))
            continuousEffect =
                fun state -> BuffBehaviourCore.appendContinuousReconcile reconcile innerContinuous state
            triggerEffect =
                fun state event ->
                    match event with
                    | Destroyed cardId when cardId = card.id ->
                        let removalEvents =
                            BuffBehaviourCore.removalEventsForSource card.id (
                                faceUpEligibleMonsters state eligible
                                |> BuffBehaviourCore.monstersWithModificationsFrom card.id
                            )

                        innerTrigger state event
                        |> ResolutionHelpers.mergeResolvedEventsBefore removalEvents
                    | Destroyed monsterCardId ->
                        match GameQueries.equippedTo state card.id with
                        | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                            innerTrigger state event
                            |> ResolutionHelpers.mergeResolvedEventsBefore [
                                ModificationRemoved (monsterCardId, card.id)
                            ]
                        | _ -> innerTrigger state event
                    | _ -> innerTrigger state event }
