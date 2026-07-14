namespace YugiohBot.CardEffects

module internal TriggerComposition =

    open YugiohBot.Duel

    let resultToResolution (result: Result<ActionResolution, GameError>) : ActionResolution =
        match result with
        | Ok resolution -> resolution
        | Error _ -> ActionResolution.Resolved []

    // Outer layer runs first; empty Resolved [] falls through to the inner trigger.
    let wrapTrigger (outer: GameState -> GameEvent -> ActionResolution option) (card: Card) : Card =
        let inner = card.triggerEffect

        { card with
            triggerEffect =
                fun state event ->
                    match outer state event with
                    | Some (ActionResolution.AwaitingInput _) as awaiting -> awaiting.Value
                    | Some (ActionResolution.Resolved []) -> inner state event
                    | Some resolution -> resolution
                    | None -> inner state event }
