namespace YugiohBot.CardEffects

module internal ResolutionHelpers =

    open YugiohBot.Duel

    let mergeResolvedEventsBefore (extraEvents: GameEvent list) (resolution: ActionResolution) =
        match resolution with
        | ActionResolution.Resolved events -> ActionResolution.Resolved (extraEvents @ events)
        | other -> other

    let mergeResolvedEventsAfter (extraEvents: GameEvent list) (resolution: ActionResolution) =
        match resolution with
        | ActionResolution.Resolved events -> ActionResolution.Resolved (events @ extraEvents)
        | other -> other

    let rec wrapContinueWith
        (transform: ActionResolution -> ActionResolution)
        (continueWith: GameAction -> Result<ActionResolution, GameError>)
        (action: GameAction)
        =
        match continueWith action with
        | Ok (ActionResolution.AwaitingInput (partialEvents, choices, nextContinueWith)) ->
            Ok (
                ActionResolution.AwaitingInput (
                    partialEvents,
                    choices,
                    wrapContinueWith transform nextContinueWith
                )
            )
        | Ok resolution -> Ok (transform resolution)
        | other -> other

    let wrapEntryHook
        (transform: ActionResolution -> ActionResolution)
        (hook: GameState -> Result<ActionResolution, GameError>)
        (state: GameState)
        =
        match hook state with
        | Ok (ActionResolution.AwaitingInput (partialEvents, choices, continueWith)) ->
            Ok (
                ActionResolution.AwaitingInput (
                    partialEvents,
                    choices,
                    wrapContinueWith transform continueWith
                )
            )
        | Ok resolution -> Ok (transform resolution)
        | other -> other
