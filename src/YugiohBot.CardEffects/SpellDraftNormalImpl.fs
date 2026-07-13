namespace YugiohBot.CardEffects

module internal SpellDraftNormalImpl =

    open YugiohBot.Duel

    let private prependResolvedEvents (extraEvents: GameEvent list) (resolution: ActionResolution) =
        match resolution with
        | ActionResolution.Resolved events -> ActionResolution.Resolved (extraEvents @ events)
        | other -> other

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

    let private modificationSource = function
        | AttackIncrease (_, source)
        | AttackDecrease (_, source)
        | DefenseIncrease (_, source)
        | DefenseDecrease (_, source)
        | SwapAttackAndDefense source -> source

    let private faceUpMonstersOnField (state: GameState) =
        state.Zones
        |> Map.toList
        |> List.collect (fun (_, zones) ->
            zones.MonsterZones
            |> List.choose id
            |> List.filter FiltersImpl.faceUp)

    let swapAttackDefenseLayer (card: Card) : Card =
        { card with
            activate =
                fun state ->
                    match card.activate state with
                    | Ok (ActionResolution.Resolved _) ->
                        let swapEvents =
                            faceUpMonstersOnField state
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
                            state.Zones
                            |> Map.toList
                            |> List.collect (fun (_, zones) ->
                                zones.MonsterZones
                                |> List.choose id
                                |> List.choose (fun fieldMonster ->
                                    if
                                        fieldMonster.Modifications
                                        |> List.exists (fun modification ->
                                            modificationSource modification = card.id)
                                    then
                                        Some (ModificationRemoved (fieldMonster.Card.id, card.id))
                                    else
                                        None))

                        card.continuousEffect state event |> prependResolvedEvents removalEvents
                    | _ -> card.continuousEffect state event }
