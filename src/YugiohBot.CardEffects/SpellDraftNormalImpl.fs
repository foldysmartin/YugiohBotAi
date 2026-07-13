namespace YugiohBot.CardEffects

module internal SpellDraftNormalImpl =

    open YugiohBot.Duel

    let lifeGainActivePlayerLayer (amount: int) (card: Card) : Card =
        { card with
            activate =
                fun state ->
                    match card.activate state with
                    | Ok (ActionResolution.Resolved _) ->
                        Ok (
                            ActionResolution.Resolved [
                                Activated card.id
                                LifePointsGained (state.ActivePlayer, amount)
                                Destroyed card.id
                            ]
                        )
                    | other -> other }

    let lifeGainSelectedPlayerLayer (amount: int) (card: Card) : Card =
        let continueWith (action: GameAction) =
            match action with
            | SelectTarget (Target.Player player) ->
                Ok (
                    ActionResolution.Resolved [
                        Activated card.id
                        LifePointsGained (player, amount)
                        Destroyed card.id
                    ]
                )
            | other -> Error (ActionNotAvailable other)

        { card with
            activate =
                fun _state ->
                    Ok (
                        ActionResolution.AwaitingInput (
                            [],
                            [ SelectTarget (Target.Player Player1); SelectTarget (Target.Player Player2) ],
                            continueWith
                        )
                    ) }

    let swapAttackDefenseLayer (card: Card) : Card =
        { card with
            activate =
                fun state ->
                    match card.activate state with
                    | Ok (ActionResolution.Resolved _) ->
                        let swapEvents =
                            BuffBehaviourCore.faceUpMonstersOnField state
                            |> List.map (fun fieldMonster ->
                                ModificationApplied (fieldMonster.Card.id, SwapAttackAndDefense card.id))

                        Ok (
                            ActionResolution.Resolved (
                                Activated card.id :: swapEvents @ [ Destroyed card.id ]
                            )
                        )
                    | other -> other
            continuousEffect =
                fun state event ->
                    match event with
                    | TurnEnded ->
                        let removalEvents =
                            BuffBehaviourCore.eligibleMonstersOnField state (fun _ -> true)
                            |> BuffBehaviourCore.monstersWithModificationsFrom card.id
                            |> BuffBehaviourCore.removalEventsForSource card.id

                        card.continuousEffect state event
                        |> ResolutionHelpers.mergeResolvedEventsBefore removalEvents
                    | _ -> card.continuousEffect state event }
