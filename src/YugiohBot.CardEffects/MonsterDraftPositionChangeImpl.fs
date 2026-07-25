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

    let private resolutionFromResult (result: Result<ActionResolution, GameError>) : ActionResolution option =
        match result with
        | Ok resolution -> Some resolution
        // (* ! *) Position-change resolvers return Ok on catalog cards; Error is a no-op fallthrough.
        | Error _ -> Some (ActionResolution.Resolvable (fun _ -> []))

    let onChangeToAttackLayer (resolveChangeToAttack: GameState -> Result<ActionResolution, GameError>) (card: Card) : Card =
        TriggerComposition.wrapTrigger (fun state event ->
            match event with
            | FlipSummoned cardId when cardId = card.id ->
                resolutionFromResult (resolveChangeToAttack state)
            | ChangedPosition cardId when cardId = card.id && isFaceUpAttack state cardId ->
                resolutionFromResult (resolveChangeToAttack state)
            | _ -> None) card

    let onChangeToDefenseLayer (resolveChangeToDefense: GameState -> Result<ActionResolution, GameError>) (card: Card) : Card =
        TriggerComposition.wrapTrigger (fun state event ->
            match event with
            | ChangedPosition cardId when cardId = card.id && isFaceUpDefense state cardId ->
                resolutionFromResult (resolveChangeToDefense state)
            | _ -> None) card
