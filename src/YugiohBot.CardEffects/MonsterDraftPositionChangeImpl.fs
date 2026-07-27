namespace YugiohBot.CardEffects

module internal MonsterDraftPositionChangeImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let private isFaceUpAttack (state: GameState) (cardId: CardId) =
        match GameQueries.findFieldMonsterByCardIdFromGameState state cardId with
        | Some (_, _, fieldMonster) -> fieldMonster.Position = FaceUpAttack
        | None -> false

    let private isFaceUpDefense (state: GameState) (cardId: CardId) =
        match GameQueries.findFieldMonsterByCardIdFromGameState state cardId with
        | Some (_, _, fieldMonster) -> fieldMonster.Position = FaceUpDefense
        | None -> false

    let private resolutionFromResult (result: Result<ActionResolution, GameError>) : ActionResolution option =
        match result with
        | Ok resolution -> Some resolution
        // (* ! *) Position-change resolvers return Ok on catalog cards; Error is a no-op fallthrough.
        | Error _ -> Some (ActionResolution.Resolvable (fun _ -> []))

    let onChangeToAttackLayer
        (resolveChangeToAttack: CardId -> GameState -> Result<ActionResolution, GameError>)
        (card: Card)
        : Card =
        TriggerComposition.wrapTrigger (fun state event ->
            match event with
            | FlipSummoned cardId when cardId = card.id ->
                resolutionFromResult (resolveChangeToAttack card.id state)
            | ChangedPosition cardId when cardId = card.id && isFaceUpAttack state cardId ->
                resolutionFromResult (resolveChangeToAttack card.id state)
            | _ -> None) card

    let onChangeToDefenseLayer
        (resolveChangeToDefense: CardId -> GameState -> Result<ActionResolution, GameError>)
        (card: Card)
        : Card =
        TriggerComposition.wrapTrigger (fun state event ->
            match event with
            | ChangedPosition cardId when cardId = card.id && isFaceUpDefense state cardId ->
                resolutionFromResult (resolveChangeToDefense card.id state)
            | _ -> None) card
