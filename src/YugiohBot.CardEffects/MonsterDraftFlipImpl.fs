namespace YugiohBot.CardEffects

module internal MonsterDraftFlipImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let private resolutionFromResult (result: Result<ActionResolution, GameError>) : ActionResolution option =
        match result with
        | Ok resolution -> Some resolution
        // (* ! *) Catalog flip/look resolvers return Ok for legal board states; Error is treated as
        // no-op so wrapTrigger can fall through rather than hiding the failure as empty Resolvable.
        | Error _ -> Some (ActionResolution.Resolvable (fun _ -> []))

    let onFlipLayer
        (resolveFlip: CardId -> Board.BoardState -> Result<ActionResolution, GameError>)
        (card: Card)
        : Card =
        TriggerComposition.wrapTrigger (fun state event ->
            match event with
            | Flipped cardId when cardId = card.Data.id ->
                resolutionFromResult (resolveFlip card.Data.id state)
            | FlipSummoned cardId when cardId = card.Data.id && BoardQueries.isMainPhase state ->
                resolutionFromResult (resolveFlip card.Data.id state)
            | LookedAtDeck (player, _, sourceCardId) when
                sourceCardId = card.Data.id
                && match BoardQueries.findCardLocation state card.Data.id with
                   | Some (BoardQueries.OnField (owner, _)) -> owner = player
                   | Some (BoardQueries.InGraveyard owner) -> owner = player
                   | _ -> false
                ->
                resolutionFromResult (LookReorder.awaitReorderFromVisibility state)
            | _ -> None) card
