namespace YugiohBot.Duel

module internal PositionEligibility =

    open YugiohBot.Board

    open YugiohBot.Duel
    let private fieldMonsterForCard (state: GameState) (cardId: CardId) : Board.FieldMonster option =
        match BoardQueries.findCardLocation (DuelStateAccess.boardOfGameState state) cardId with
        | Some (BoardQueries.OnField (player, FieldZone.MonsterZone zoneIndex)) when player = state.PlayerTurn ->
            match (PlayerPair.get player state.Zones).MonsterZones.[zoneIndex] with
            | Some monster when monster.Card.id = cardId -> Some monster
            | _ -> None
        | _ -> None

    let private canChangeMonsterPosition (state: GameState) (monster: Board.FieldMonster) =
        monster.SummonedOnTurn <> state.TurnNumber
        && monster.PositionChangedOnTurn <> Some state.TurnNumber

    let validateFlipSummon (state: GameState) (cardId: CardId) : Result<ActionResolution, DuelError> =
        match fieldMonsterForCard state cardId with
        | None -> Error (CardNotOnField cardId)
        | Some monster ->
            if monster.SummonedOnTurn = state.TurnNumber then
                Error (MonsterSummonedThisTurn cardId)
            elif monster.PositionChangedOnTurn = Some state.TurnNumber then
                Error (PositionAlreadyChanged cardId)
            else
                match monster.Position with
                | FaceDownDefense -> Ok (ActionResolution.Resolvable (fun _ -> [ FlipSummoned cardId ]))
                | _ -> Error (InvalidPositionForFlip cardId)

    let validateChangePosition (state: GameState) (cardId: CardId) : Result<ActionResolution, DuelError> =
        match fieldMonsterForCard state cardId with
        | None -> Error (CardNotOnField cardId)
        | Some monster ->
            if monster.SummonedOnTurn = state.TurnNumber then
                Error (MonsterSummonedThisTurn cardId)
            elif monster.PositionChangedOnTurn = Some state.TurnNumber then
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
