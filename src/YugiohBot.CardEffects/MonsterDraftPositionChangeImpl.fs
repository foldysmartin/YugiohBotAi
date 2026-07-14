namespace YugiohBot.CardEffects

module internal MonsterDraftPositionChangeImpl =

    open YugiohBot.Duel

    let private isFaceUpAttack (state: GameState) (cardId: CardId) =
        match GameQueries.findFieldMonsterByCardId state cardId with
        | Some (_, _, fieldMonster) -> fieldMonster.Position = FaceUpAttack
        | None -> false

    let private isFaceUpDefense (state: GameState) (cardId: CardId) =
        match GameQueries.findFieldMonsterByCardId state cardId with
        | Some (_, _, fieldMonster) -> fieldMonster.Position = FaceUpDefense
        | None -> false

    let onChangeToAttackLayer (resolveChangeToAttack: GameState -> Result<ActionResolution, GameError>) (card: Card) : Card =
        TriggerComposition.wrapTrigger (fun state event ->
            match event with
            | FlipSummoned cardId when cardId = card.id ->
                Some (TriggerComposition.resultToResolution (resolveChangeToAttack state))
            | ChangedPosition cardId when cardId = card.id && isFaceUpAttack state cardId ->
                Some (TriggerComposition.resultToResolution (resolveChangeToAttack state))
            | _ -> None) card

    let onChangeToDefenseLayer (resolveChangeToDefense: GameState -> Result<ActionResolution, GameError>) (card: Card) : Card =
        TriggerComposition.wrapTrigger (fun state event ->
            match event with
            | ChangedPosition cardId when cardId = card.id && isFaceUpDefense state cardId ->
                Some (TriggerComposition.resultToResolution (resolveChangeToDefense state))
            | _ -> None) card
