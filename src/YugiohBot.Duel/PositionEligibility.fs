namespace YugiohBot.Duel

module internal PositionEligibility =

    open YugiohBot.Board
    open YugiohBot.ValueObjects

    open YugiohBot.Duel
    let private fieldMonsterForCard (state: GameState) (cardId: CardId) : Board.FieldMonster option =
        match BoardQueries.findCardLocation (DuelStateAccess.boardOfGameState state) cardId with
        | Some (BoardQueries.OnField (player, FieldZone.MonsterZone _)) when player = state.PlayerTurn ->
            (PlayerPair.get player state.Zones).MonsterZones
            |> ZoneRow.tryFind (fun monster -> monster.Card.id = cardId)
        | _ -> None

    let private canChangeMonsterPosition (state: GameState) (monster: Board.FieldMonster) =
        monster.SummonedOnTurn <> (Positive.value state.TurnNumber)
        && monster.PositionChangedOnTurn <> Some (Positive.value state.TurnNumber)

    let validateFlipSummon (state: GameState) (cardId: CardId) : Result<ActionResolution, DuelError> =
        match fieldMonsterForCard state cardId with
        | None -> Error (CardNotOnField cardId)
        | Some monster ->
            if monster.SummonedOnTurn = (Positive.value state.TurnNumber) then
                Error (MonsterSummonedThisTurn cardId)
            elif monster.PositionChangedOnTurn = Some (Positive.value state.TurnNumber) then
                Error (PositionAlreadyChanged cardId)
            else
                match monster.Position with
                | FaceDownDefense -> Ok (ActionResolution.Resolvable (fun _ -> [ FlipSummoned cardId ]))
                | _ -> Error (InvalidPositionForFlip cardId)

    let validateChangePosition (state: GameState) (cardId: CardId) : Result<ActionResolution, DuelError> =
        match fieldMonsterForCard state cardId with
        | None -> Error (CardNotOnField cardId)
        | Some monster ->
            if monster.SummonedOnTurn = (Positive.value state.TurnNumber) then
                Error (MonsterSummonedThisTurn cardId)
            elif monster.PositionChangedOnTurn = Some (Positive.value state.TurnNumber) then
                Error (PositionAlreadyChanged cardId)
            else
                match monster.Position with
                | FaceUpAttack | FaceUpDefense -> Ok (ActionResolution.Resolvable (fun _ -> [ ChangedPosition cardId ]))
                | FaceDownDefense -> Error (InvalidPositionForChange cardId)

    let canFlipSummon (state: GameState) (cardId: CardId) : bool =
        match fieldMonsterForCard state cardId with
        | None -> false
        | Some monster when canChangeMonsterPosition state monster ->
            monster.Position = FaceDownDefense
        | Some _ -> false

    let canChangePosition (state: GameState) (cardId: CardId) : bool =
        match fieldMonsterForCard state cardId with
        | None -> false
        | Some monster when canChangeMonsterPosition state monster ->
            match monster.Position with
            | FaceUpAttack | FaceUpDefense -> true
            | FaceDownDefense -> false
        | Some _ -> false
