namespace YugiohBot.CardEffects

module internal ResolutionHelpers =

    open YugiohBot.Duel

    let mergeResolvedEventsBefore (extraEvents: GameEvent list) (resolution: ActionResolution) =
        match resolution with
        | ActionResolution.Resolved events -> ActionResolution.Resolved (extraEvents @ events)
        | other -> other
