namespace YugiohBot.CardEffects

module internal MonsterDraftPositionChangeImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let private isFaceUpAttack (state: Board.BoardState) (cardId: CardId) =
        match BoardQueries.findFieldMonsterByCardId state cardId with
        | Some (_, _, fieldMonster) -> fieldMonster.Position = FaceUpAttack
        | None -> false

    let private isFaceUpDefense (state: Board.BoardState) (cardId: CardId) =
        match BoardQueries.findFieldMonsterByCardId state cardId with
        | Some (_, _, fieldMonster) -> fieldMonster.Position = FaceUpDefense
        | None -> false

    let private resolutionFromResult (result: Result<ActionResolution, DuelError>) : ActionResolution option =
        match result with
        | Ok resolution -> Some resolution
        // (* ! *) Position-change resolvers return Ok on catalog cards; Error is a no-op fallthrough.
        | Error _ -> Some (ActionResolution.Resolvable (fun _ -> []))

    let onChangeToAttackLayer
        (resolveChangeToAttack: CardId -> Board.BoardState -> Result<ActionResolution, DuelError>)
        (card: Card)
        : Card =
        TriggerComposition.wrapTrigger (fun state event ->
            match event with
            | FlipSummoned cardId when cardId = card.Data.id ->
                resolutionFromResult (resolveChangeToAttack card.Data.id state)
            | ChangedPosition cardId when cardId = card.Data.id && isFaceUpAttack state cardId ->
                resolutionFromResult (resolveChangeToAttack card.Data.id state)
            | _ -> None) card

    let onChangeToDefenseLayer
        (resolveChangeToDefense: CardId -> Board.BoardState -> Result<ActionResolution, DuelError>)
        (card: Card)
        : Card =
        TriggerComposition.wrapTrigger (fun state event ->
            match event with
            | ChangedPosition cardId when cardId = card.Data.id && isFaceUpDefense state cardId ->
                resolutionFromResult (resolveChangeToDefense card.Data.id state)
            | _ -> None) card
