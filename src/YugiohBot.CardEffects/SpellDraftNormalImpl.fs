namespace YugiohBot.CardEffects

module internal SpellDraftNormalImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let lifeGainActivePlayerLayer (amount: int) (card: Card) : Card =
        TriggerComposition.wrapTrigger (fun state event ->
            match event with
            | Activated (cardId, _, _) when cardId = card.Data.id ->
                Some (
                    ActionResolution.Resolvable (fun _ -> [
                        LifePointsGained (state.PlayerTurn, amount)
                        Destroyed card.Data.id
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
                        Destroyed card.Data.id
                    ])
                )
            | other -> Error (ActionNotAvailable other)

        TriggerComposition.wrapTrigger (fun _state event ->
            match event with
            | Activated (cardId, _, _) when cardId = card.Data.id ->
                Some (
                    ActionResolution.AwaitingInput (
                        [ SelectTarget (Target.Player Player1); SelectTarget (Target.Player Player2) ],
                        continueWith
                    )
                )
            | _ -> None) card

    let swapAttackDefenseLayer (card: Card) : Card =
        let innerTrigger = card.Effects.triggerEffect

        { card with
            Effects =
                { card.Effects with
                    triggerEffect =
                        fun state event ->
                            match event with
                            | Activated (cardId, _, _) when cardId = card.Data.id ->
                                ActionResolution.Resolvable (fun resolveState ->
                                    let swapEvents =
                                        BuffBehaviourCore.faceUpMonstersOnField resolveState
                                        |> List.map (fun fieldMonster ->
                                            ModificationApplied (fieldMonster.Card.id, SwapAttackAndDefense card.Data.id))

                                    swapEvents @ [ Destroyed card.Data.id ])
                            | TurnEnded ->
                                let removalEvents =
                                    BuffBehaviourCore.allMonstersOnField state
                                    |> BuffBehaviourCore.monstersWithModificationsFrom card.Data.id
                                    |> BuffBehaviourCore.removalEventsForSource card.Data.id

                                innerTrigger state event
                                |> ResolutionHelpers.mergeResolvedEventsBefore removalEvents
                            | _ -> innerTrigger state event } }
