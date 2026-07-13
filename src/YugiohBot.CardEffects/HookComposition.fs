namespace YugiohBot.CardEffects

module internal HookComposition =

    open YugiohBot.Duel

    // Outer layer runs first; empty Resolved [] falls through to the inner hook.

    let wrapResolveFlip (outer: GameState -> Result<ActionResolution, GameError>) (card: Card) : Card =
        let inner = card.resolveFlip

        { card with
            resolveFlip =
                fun state ->
                    match outer state with
                    | Ok (ActionResolution.AwaitingInput _) as awaiting -> awaiting
                    | Ok (ActionResolution.Resolved []) -> inner state
                    | other -> other }

    let wrapResolveChangeToAttack (outer: GameState -> Result<ActionResolution, GameError>) (card: Card) : Card =
        let inner = card.resolveChangeToAttack

        { card with
            resolveChangeToAttack =
                fun state ->
                    match outer state with
                    | Ok (ActionResolution.AwaitingInput _) as awaiting -> awaiting
                    | Ok (ActionResolution.Resolved []) -> inner state
                    | other -> other }

    let wrapResolveChangeToDefense (outer: GameState -> Result<ActionResolution, GameError>) (card: Card) : Card =
        let inner = card.resolveChangeToDefense

        { card with
            resolveChangeToDefense =
                fun state ->
                    match outer state with
                    | Ok (ActionResolution.AwaitingInput _) as awaiting -> awaiting
                    | Ok (ActionResolution.Resolved []) -> inner state
                    | other -> other }
