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
