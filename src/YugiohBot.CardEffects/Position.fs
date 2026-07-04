namespace YugiohBot.CardEffects

module internal Position =

    open YugiohBot.Duel

    let private canChangeMonsterPosition (state: GameState) (monster: FieldMonster) =
        monster.SummonedOnTurn <> state.TurnNumber
        && monster.PositionChangedOnTurn <> Some state.TurnNumber

    let private fieldMonsterForCard (state: GameState) (card: Card) : (int * FieldMonster) option =
        match GameQueries.findCardLocation state card.id with
        | InMonsterZone (player, zoneIndex) when player = GameQueries.activePlayer state ->
            match GameQueries.activePlayerZones state |> fun zones -> zones.MonsterZones.[zoneIndex] with
            | Some monster when monster.Card.id = card.id -> Some (zoneIndex, monster)
            | _ -> None
        | _ -> None

    let validateFlipSummon (state: GameState) (card: Card) : Result<ActionResolution, GameError> =
        match fieldMonsterForCard state card with
        | None -> Error (CardNotOnField card.id)
        | Some (zoneIndex, monster) ->
            if monster.SummonedOnTurn = state.TurnNumber then
                Error (MonsterSummonedThisTurn zoneIndex)
            elif monster.PositionChangedOnTurn = Some state.TurnNumber then
                Error (PositionAlreadyChanged zoneIndex)
            else
                match monster.Position with
                | FaceDownDefense -> Ok (ActionResolution.Resolved [ Flipped card.id ])
                | _ -> Error (InvalidPositionForFlip zoneIndex)

    let validateChangePosition (state: GameState) (card: Card) : Result<ActionResolution, GameError> =
        match fieldMonsterForCard state card with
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

    let positionActions (state: GameState) (card: Card) : CardAction list =
        match fieldMonsterForCard state card with
        | None -> []
        | Some (_, monster) when canChangeMonsterPosition state monster ->
            match monster.Position with
            | FaceDownDefense -> [ CardAction.FlipSummon ]
            | FaceUpAttack | FaceUpDefense -> [ CardAction.ChangePosition ]
        | Some _ -> []
