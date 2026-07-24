namespace YugiohBot.CardEffects

module internal MonsterDraftFlipImpl =

    open YugiohBot.Duel

    let onFlipLayer (resolveFlip: GameState -> Result<ActionResolution, GameError>) (card: Card) : Card =
        TriggerComposition.wrapTrigger (fun state event ->
            match event with
            | Flipped cardId when cardId = card.id ->
                Some (TriggerComposition.resultToResolution (resolveFlip state))
            | FlipSummoned cardId when cardId = card.id && GameQueries.isMainPhase state ->
                Some (TriggerComposition.resultToResolution (resolveFlip state))
            | _ -> None) card

    let onFlipLookReorderLayer (lookCount: int) (card: Card) : Card =
        TriggerComposition.wrapTrigger (fun state event ->
            match event with
            | Flipped cardId when cardId = card.id ->
                Some (TriggerComposition.resultToResolution (LookReorder.resolve lookCount state))
            | FlipSummoned cardId when cardId = card.id && GameQueries.isMainPhase state ->
                Some (TriggerComposition.resultToResolution (LookReorder.resolve lookCount state))
            | LookedAtDeck (player, _) when
                player = state.ActivePlayer
                && match GameQueries.findCardLocation state card.id with
                   | OnField (owner, _) -> owner = player
                   | InGraveyard owner -> owner = player
                   | _ -> false
                ->
                Some (TriggerComposition.resultToResolution (LookReorder.awaitReorderFromVisibility state))
            | _ -> None) card
