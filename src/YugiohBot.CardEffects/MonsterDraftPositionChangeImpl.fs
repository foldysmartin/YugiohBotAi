namespace YugiohBot.CardEffects

module internal MonsterDraftPositionChangeImpl =

    open YugiohBot.Duel

    let onChangeToAttackLayer (resolveChangeToAttack: GameState -> Result<ActionResolution, GameError>) (card: Card) : Card =
        { card with resolveChangeToAttack = fun state -> resolveChangeToAttack state }

    let onChangeToDefenseLayer (resolveChangeToDefense: GameState -> Result<ActionResolution, GameError>) (card: Card) : Card =
        { card with resolveChangeToDefense = fun state -> resolveChangeToDefense state }
