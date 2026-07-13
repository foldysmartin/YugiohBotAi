namespace YugiohBot.CardEffects

module internal MonsterDraftPositionChangeImpl =

    open YugiohBot.Duel

    let onChangeToAttackLayer (resolveChangeToAttack: GameState -> Result<ActionResolution, GameError>) (card: Card) : Card =
        HookComposition.wrapResolveChangeToAttack resolveChangeToAttack card

    let onChangeToDefenseLayer (resolveChangeToDefense: GameState -> Result<ActionResolution, GameError>) (card: Card) : Card =
        HookComposition.wrapResolveChangeToDefense resolveChangeToDefense card
