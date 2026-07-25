namespace YugiohBot.CardEffects

module internal MonsterDraftFlipImpl =

    open YugiohBot.Duel

    let private resolutionFromResult (result: Result<ActionResolution, GameError>) : ActionResolution option =
        match result with
        | Ok resolution -> Some resolution
        // (* ! *) Catalog flip/look resolvers return Ok for legal board states; Error is treated as
        // no-op so wrapTrigger can fall through rather than hiding the failure as empty Resolvable.
        | Error _ -> Some (ActionResolution.Resolvable (fun _ -> []))

    let onFlipLayer (resolveFlip: GameState -> Result<ActionResolution, GameError>) (card: Card) : Card =
        TriggerComposition.wrapTrigger (fun state event ->
            match event with
            | Flipped cardId when cardId = card.id ->
                resolutionFromResult (resolveFlip state)
            | FlipSummoned cardId when cardId = card.id && GameQueries.isMainPhase state ->
                resolutionFromResult (resolveFlip state)
            | _ -> None) card

    let onFlipLookReorderLayer (lookCount: int) (card: Card) : Card =
        TriggerComposition.wrapTrigger (fun state event ->
            match event with
            | Flipped cardId when cardId = card.id ->
                // LookReorder.resolve always returns Ok (empty look when deck is empty).
                resolutionFromResult (LookReorder.resolve lookCount state)
            | FlipSummoned cardId when cardId = card.id && GameQueries.isMainPhase state ->
                resolutionFromResult (LookReorder.resolve lookCount state)
            | LookedAtDeck (player, _) when
                player = state.ActivePlayer
                && match GameQueries.findCardLocation state card.id with
                   | OnField (owner, _) -> owner = player
                   | InGraveyard owner -> owner = player
                   | _ -> false
                ->
                resolutionFromResult (LookReorder.awaitReorderFromVisibility state)
            | _ -> None) card
