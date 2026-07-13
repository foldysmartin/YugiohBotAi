namespace YugiohBot.CardEffects

module internal MonsterDraftFlipImpl =

    open YugiohBot.Duel

    let onFlipLayer (resolveFlip: GameState -> Result<ActionResolution, GameError>) (card: Card) : Card =
        HookComposition.wrapResolveFlip resolveFlip card
