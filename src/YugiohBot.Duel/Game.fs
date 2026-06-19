namespace YugiohBot.Duel

module internal Game =

    open YugiohBot.Duel

    let private openingHandSize = 5
    let private monsterZoneCount = 5
    let private emptyMonsterZones = List.init monsterZoneCount (fun _ -> None)

    let private opponentOf = function
        | Player1 -> Player2
        | Player2 -> Player1

    let private shouldSkipDraw (state: GameState) =
        state.TurnNumber = 1

    let private drawOneCard (state: GameState) : GameState =
        let activePlayer = state.ActivePlayer
        let zones = state.Zones.[activePlayer]

        match zones.Deck with
        | [] ->
            { state with GameOver = Some (opponentOf activePlayer, DeckOut activePlayer) }
        | card :: restDeck ->
            let updatedZones = { zones with Deck = restDeck; Hand = card :: zones.Hand }

            { state with Zones = state.Zones |> Map.add activePlayer updatedZones }

    let private advanceToMainPhase (state: GameState) : GameState =
        if state.GameOver.IsSome then
            state
        elif shouldSkipDraw state then
            { state with Phase = MainPhase }
        else
            let afterDraw = drawOneCard state

            if afterDraw.GameOver.IsSome then
                afterDraw
            else
                { afterDraw with Phase = MainPhase }

    let private isValidZoneIndex zoneIndex =
        zoneIndex >= 0 && zoneIndex < monsterZoneCount

    let private getActiveZones (state: GameState) =
        state.Zones.[state.ActivePlayer]

    let private canNormalSummonOrSet (state: GameState) =
        getActiveZones(state).NormalSummonOnTurn <> Some state.TurnNumber

    let private emptyZoneIndices (zones: PlayerZones) =
        zones.MonsterZones
        |> List.mapi (fun i zone -> if zone.IsNone then Some i else None)
        |> List.choose id

    let private monsterCardsInHand (zones: PlayerZones) =
        zones.Hand
        |> List.filter (function
            { info = Monster _ } -> true
            | _ -> false)

    let private validateSummonOrSet
        (state: GameState)
        (handCardId: CardId)
        (zoneIndex: int)
        : Result<Card * PlayerZones, GameError> =
        if not (canNormalSummonOrSet state) then
            Error NormalSummonAlreadyUsed
        elif not (isValidZoneIndex zoneIndex) then
            Error (InvalidZoneIndex zoneIndex)
        else
            let zones = getActiveZones state

            match zones.MonsterZones.[zoneIndex] with
            | Some _ -> Error (ZoneOccupied zoneIndex)
            | None ->
                match zones.Hand |> List.tryFind (fun card -> card.id = handCardId) with
                | None -> Error (CardNotInHand handCardId)
                | Some card ->
                    match card.info with
                    | Monster _ -> Ok (card, zones)
                    | _ -> Error (NotAMonster handCardId)

    let private placeMonsterInZone
        (state: GameState)
        (zones: PlayerZones)
        (card: Card)
        (zoneIndex: int)
        (position: Position)
        : GameState =
        let fieldMonster = {
            Card = card
            Position = position
            SummonedOnTurn = state.TurnNumber
            PositionChangedOnTurn = None
        }

        let updatedMonsterZones =
            zones.MonsterZones |> List.mapi (fun i existing -> if i = zoneIndex then Some fieldMonster else existing)

        let updatedZones = {
            zones with
                Hand = zones.Hand |> List.filter (fun c -> c.id <> card.id)
                MonsterZones = updatedMonsterZones
                NormalSummonOnTurn = Some state.TurnNumber
        }

        { state with Zones = state.Zones |> Map.add state.ActivePlayer updatedZones }

    let private applyNormalSummon (state: GameState) (handCardId: CardId) (zoneIndex: int) : Result<GameState, GameError> =
        validateSummonOrSet state handCardId zoneIndex
        |> Result.map (fun (card, zones) -> placeMonsterInZone state zones card zoneIndex FaceUpAttack)

    let private applySetMonster (state: GameState) (handCardId: CardId) (zoneIndex: int) : Result<GameState, GameError> =
        validateSummonOrSet state handCardId zoneIndex
        |> Result.map (fun (card, zones) -> placeMonsterInZone state zones card zoneIndex FaceDownDefense)

    let private canChangeMonsterPosition (state: GameState) (monster: FieldMonster) =
        monster.SummonedOnTurn <> state.TurnNumber
        && monster.PositionChangedOnTurn <> Some state.TurnNumber

    let private validateMonsterInZone (state: GameState) (zoneIndex: int) : Result<FieldMonster * PlayerZones, GameError> =
        if not (isValidZoneIndex zoneIndex) then
            Error (InvalidZoneIndex zoneIndex)
        else
            let zones = getActiveZones state

            match zones.MonsterZones.[zoneIndex] with
            | None -> Error (ZoneEmpty zoneIndex)
            | Some monster ->
                if monster.SummonedOnTurn = state.TurnNumber then
                    Error (MonsterSummonedThisTurn zoneIndex)
                elif monster.PositionChangedOnTurn = Some state.TurnNumber then
                    Error (PositionAlreadyChanged zoneIndex)
                else
                    Ok (monster, zones)

    let private updateMonsterInZone
        (state: GameState)
        (zones: PlayerZones)
        (zoneIndex: int)
        (monster: FieldMonster)
        : GameState =
        let updatedMonsterZones =
            zones.MonsterZones |> List.mapi (fun i existing -> if i = zoneIndex then Some monster else existing)

        let updatedZones = { zones with MonsterZones = updatedMonsterZones }

        { state with Zones = state.Zones |> Map.add state.ActivePlayer updatedZones }

    let private applyFlipMonster (state: GameState) (zoneIndex: int) : Result<GameState, GameError> =
        validateMonsterInZone state zoneIndex
        |> Result.bind (fun (monster, zones) ->
            match monster.Position with
            | FaceDownDefense ->
                let updatedMonster = {
                    monster with
                        Position = FaceUpAttack
                        PositionChangedOnTurn = Some state.TurnNumber
                }

                Ok (updateMonsterInZone state zones zoneIndex updatedMonster)
            | _ -> Error (InvalidPositionForFlip zoneIndex))

    let private applyChangePosition (state: GameState) (zoneIndex: int) : Result<GameState, GameError> =
        validateMonsterInZone state zoneIndex
        |> Result.bind (fun (monster, zones) ->
            match monster.Position with
            | FaceUpAttack ->
                let updatedMonster = {
                    monster with
                        Position = FaceUpDefense
                        PositionChangedOnTurn = Some state.TurnNumber
                }

                Ok (updateMonsterInZone state zones zoneIndex updatedMonster)
            | FaceUpDefense ->
                let updatedMonster = {
                    monster with
                        Position = FaceUpAttack
                        PositionChangedOnTurn = Some state.TurnNumber
                }

                Ok (updateMonsterInZone state zones zoneIndex updatedMonster)
            | FaceDownDefense -> Error (InvalidPositionForChange zoneIndex))

    let private enumerateSummonActions (state: GameState) : GameAction list =
        if not (canNormalSummonOrSet state) then
            []
        else
            let zones = getActiveZones state
            let emptyZones = emptyZoneIndices zones

            monsterCardsInHand zones
            |> List.collect (fun card ->
                emptyZones
                |> List.collect (fun zoneIndex ->
                    [ NormalSummon (card.id, zoneIndex); SetMonster (card.id, zoneIndex) ]))

    let private enumeratePositionActions (state: GameState) : GameAction list =
        getActiveZones state
        |> fun zones ->
            zones.MonsterZones
            |> List.mapi (fun zoneIndex monsterOpt ->
                match monsterOpt with
                | None -> []
                | Some monster when canChangeMonsterPosition state monster ->
                    match monster.Position with
                    | FaceDownDefense -> [ FlipMonster zoneIndex ]
                    | FaceUpAttack | FaceUpDefense -> [ ChangePosition zoneIndex ]
                | Some _ -> [])
            |> List.collect id

    let createGame (firstPlayer: PlayerId) (player1Deck: Card list) (player2Deck: Card list) : Result<GameState, SetupError> =
        let validateDeck playerId deck =
            let count = List.length deck
            if count < openingHandSize then
                Error (DeckTooSmall (playerId, openingHandSize, count))
            else
                Ok deck

        match validateDeck Player1 player1Deck with
        | Error e -> Error e
        | Ok p1Deck ->
            match validateDeck Player2 player2Deck with
            | Error e -> Error e
            | Ok p2Deck ->
                let p1Hand, p1Rest = List.splitAt openingHandSize p1Deck
                let p2Hand, p2Rest = List.splitAt openingHandSize p2Deck

                let initialState = {
                    ActivePlayer = firstPlayer
                    TurnNumber = 1
                    Phase = DrawPhase
                    Zones =
                        Map.ofList [
                            Player1,
                                { Deck = p1Rest
                                  Hand = p1Hand
                                  MonsterZones = emptyMonsterZones
                                  NormalSummonOnTurn = None }
                            Player2,
                                { Deck = p2Rest
                                  Hand = p2Hand
                                  MonsterZones = emptyMonsterZones
                                  NormalSummonOnTurn = None }
                        ]
                    GameOver = None
                }

                Ok (advanceToMainPhase initialState)

    let private mainPhaseTransitionActions (state: GameState) : GameAction list =
        if state.TurnNumber = 1 then
            [ EnterEndPhase ]
        else
            [ EnterBattlePhase; EnterEndPhase ]

    let actions (state: GameState) : GameAction list =
        match state.GameOver with
        | Some _ -> []
        | None ->
            match state.Phase with
            | MainPhase ->
                enumerateSummonActions state
                |> List.append (enumeratePositionActions state)
                |> List.append (mainPhaseTransitionActions state)
            | BattlePhase -> [ EnterEndPhase ]
            | DrawPhase | StandbyPhase -> []

    let apply (state: GameState) (action: GameAction) : Result<GameState, GameError> =
        if state.GameOver.IsSome then
            Error GameIsOver
        else
            match action with
            | EnterEndPhase ->
                match state.Phase with
                | MainPhase | BattlePhase ->
                    let nextState =
                        { state with
                            ActivePlayer = opponentOf state.ActivePlayer
                            TurnNumber = state.TurnNumber + 1 }

                    Ok (advanceToMainPhase nextState)
                | _ -> Error (ActionNotAvailable action)
            | NormalSummon (handCardId, zoneIndex) ->
                if state.Phase <> MainPhase then
                    Error (ActionNotAvailable action)
                else
                    applyNormalSummon state handCardId zoneIndex
            | SetMonster (handCardId, zoneIndex) ->
                if state.Phase <> MainPhase then
                    Error (ActionNotAvailable action)
                else
                    applySetMonster state handCardId zoneIndex
            | FlipMonster zoneIndex ->
                if state.Phase <> MainPhase then
                    Error (ActionNotAvailable action)
                else
                    applyFlipMonster state zoneIndex
            | ChangePosition zoneIndex ->
                if state.Phase <> MainPhase then
                    Error (ActionNotAvailable action)
                else
                    applyChangePosition state zoneIndex
            | EnterBattlePhase ->
                match state.Phase with
                | MainPhase when state.TurnNumber = 1 -> Error BattlePhaseNotAllowedOnTurnOne
                | MainPhase -> Ok { state with Phase = BattlePhase }
                | _ -> Error (ActionNotAvailable action)
