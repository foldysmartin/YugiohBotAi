namespace YugiohBot.CardEffects

module internal Position =

    open YugiohBot.Duel

    let private canChangeMonsterPosition (state: GameState) (monster: FieldMonster) =
        monster.SummonedOnTurn <> state.TurnNumber
        && monster.PositionChangedOnTurn <> Some state.TurnNumber

    let validateFlipSummon (state: GameState) (card: Card) : Result<ActionResolution, GameError> =
        match FieldLookup.fieldMonsterForCard state card with
        | None -> Error (CardNotOnField card.id)
        | Some (zoneIndex, monster) ->
            if monster.SummonedOnTurn = state.TurnNumber then
                Error (MonsterSummonedThisTurn zoneIndex)
            elif monster.PositionChangedOnTurn = Some state.TurnNumber then
                Error (PositionAlreadyChanged zoneIndex)
            else
                match monster.Position with
                | FaceDownDefense -> Ok (ActionResolution.Resolved [ FlipSummoned card.id ])
                | _ -> Error (InvalidPositionForFlip zoneIndex)

    let validateChangePosition (state: GameState) (card: Card) : Result<ActionResolution, GameError> =
        match FieldLookup.fieldMonsterForCard state card with
        | None -> Error (CardNotOnField card.id)
        | Some (zoneIndex, monster) ->
            if monster.SummonedOnTurn = state.TurnNumber then
                Error (MonsterSummonedThisTurn zoneIndex)
            elif monster.PositionChangedOnTurn = Some state.TurnNumber then
                Error (PositionAlreadyChanged zoneIndex)
            else
                match monster.Position with
                | FaceUpAttack | FaceUpDefense -> Ok (ActionResolution.Resolved [ ChangedPosition card.id ])
                | FaceDownDefense -> Error (InvalidPositionForChange zoneIndex)

    let canFlipSummon (state: GameState) (card: Card) : bool =
        match FieldLookup.fieldMonsterForCard state card with
        | None -> false
        | Some (_, monster) when canChangeMonsterPosition state monster ->
            monster.Position = FaceDownDefense
        | Some _ -> false

    let canChangePosition (state: GameState) (card: Card) : bool =
        match FieldLookup.fieldMonsterForCard state card with
        | None -> false
        | Some (_, monster) when canChangeMonsterPosition state monster ->
            match monster.Position with
            | FaceUpAttack | FaceUpDefense -> true
            | FaceDownDefense -> false
        | Some _ -> false
