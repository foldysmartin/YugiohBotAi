namespace YugiohBot.CardEffects

module internal SpellDraftNormalImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let lifeGainActivePlayerLayer (amount: int) (card: Card) : Card =
        TriggerComposition.wrapTrigger (fun state event ->
            match event with
            | Activated cardId when cardId = card.id ->
                Some (
                    ActionResolution.Resolvable (fun _ -> [
                        LifePointsGained (state.AnsweringPlayer, amount)
                        Destroyed card.id
                    ])
                )
            | _ -> None) card

    let lifeGainSelectedPlayerLayer (amount: int) (card: Card) : Card =
        let continueWith (action: GameAction) =
            match action with
            | SelectTarget (Target.Player player) ->
                Ok (
                    ActionResolution.Resolvable (fun _ -> [
                        LifePointsGained (player, amount)
                        Destroyed card.id
                    ])
                )
            | other -> Error (ActionNotAvailable other)

        TriggerComposition.wrapTrigger (fun _state event ->
            match event with
            | Activated cardId when cardId = card.id ->
                Some (
                    ActionResolution.AwaitingInput (
                        [ SelectTarget (Target.Player Player1); SelectTarget (Target.Player Player2) ],
                        continueWith
                    )
                )
            | _ -> None) card

    let swapAttackDefenseLayer (card: Card) : Card =
        let innerTrigger = card.triggerEffect

        { card with
            triggerEffect =
                fun state event ->
                    match event with
                    | Activated cardId when cardId = card.id ->
                        ActionResolution.Resolvable (fun resolveState ->
                            let swapEvents =
                                BuffBehaviourCore.faceUpMonstersOnField resolveState
                                |> List.map (fun fieldMonster ->
                                    ModificationApplied (fieldMonster.Card.id, SwapAttackAndDefense card.id))

                            swapEvents @ [ Destroyed card.id ])
                    | TurnEnded ->
                        let removalEvents =
                            BuffBehaviourCore.allMonstersOnField state
                            |> BuffBehaviourCore.monstersWithModificationsFrom card.id
                            |> BuffBehaviourCore.removalEventsForSource card.id

                        innerTrigger state event
                        |> ResolutionHelpers.mergeResolvedEventsBefore removalEvents
                    | _ -> innerTrigger state event }
