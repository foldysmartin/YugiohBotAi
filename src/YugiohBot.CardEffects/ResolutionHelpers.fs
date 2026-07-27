namespace YugiohBot.CardEffects

module internal ResolutionHelpers =

    open YugiohBot.Board

    open YugiohBot.Duel
    let mergeResolvedEventsBefore (extraEvents: Event list) (resolution: ActionResolution) =
        match resolution with
        | ActionResolution.Resolvable resolve ->
            ActionResolution.Resolvable (fun state -> extraEvents @ resolve state)
        | other -> other
