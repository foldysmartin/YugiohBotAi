namespace YugiohBot.Duel

module internal Game =

    open YugiohBot.Duel

    let private openingHandSize = 5
    let private startingLifePoints = 8000
    let private monsterZoneCount = 5
    let private emptyMonsterZones = List.init monsterZoneCount (fun _ -> None)
    let private initialLifePoints =
        Map.ofList [ Player1, startingLifePoints; Player2, startingLifePoints ]

    let private opponentOf = GameQueriesImpl.opponent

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

    let private advanceToMainPhase1 (state: GameState) : GameState =
        if state.GameOver.IsSome then
            state
        elif shouldSkipDraw state then
            { state with Phase = MainPhase1 }
        else
            let afterDraw = drawOneCard state

            if afterDraw.GameOver.IsSome then
                afterDraw
            else
                { afterDraw with Phase = MainPhase1 }

    let private isValidZoneIndex zoneIndex =
        zoneIndex >= 0 && zoneIndex < monsterZoneCount

    let private getActiveZones (state: GameState) =
        GameQueriesImpl.activePlayerZones state

    let private cardActionToGameAction (state: GameState) (card: Card) (cardAction: CardAction) : GameAction option =
        match cardAction with
        | CardAction.DeclareNormalSummon ->
            Some (NormalSummon card.id)
        | CardAction.DeclareNormalSet ->
            Some (SetMonster card.id)
        | CardAction.FlipSummon ->
            match GameQueriesImpl.findCardLocation state card.id with
            | InMonsterZone (player, zoneIndex) when player = state.ActivePlayer -> Some (FlipMonster zoneIndex)
            | _ -> None
        | CardAction.ChangePosition ->
            match GameQueriesImpl.findCardLocation state card.id with
            | InMonsterZone (player, zoneIndex) when player = state.ActivePlayer -> Some (ChangePosition zoneIndex)
            | _ -> None
        | CardAction.Attack target ->
            match GameQueriesImpl.findCardLocation state card.id with
            | InMonsterZone (player, zoneIndex) when player = state.ActivePlayer ->
                Some (Attack (zoneIndex, target))
            | _ -> None

    let private aggregateMainPhaseCardActions (state: GameState) : GameAction list =
        let zones = getActiveZones state

        let fromHand =
            zones.Hand
            |> List.collect (fun card ->
                card.actions state
                |> List.choose (cardActionToGameAction state card))

        let fromField =
            zones.MonsterZones
            |> List.choose id
            |> List.collect (fun fieldMonster ->
                fieldMonster.Card.actions state
                |> List.choose (cardActionToGameAction state fieldMonster.Card))

        fromHand @ fromField

    let private aggregateBattlePhaseCardActions (state: GameState) : GameAction list =
        let zones = getActiveZones state

        zones.MonsterZones
        |> List.choose id
        |> List.collect (fun fieldMonster ->
            fieldMonster.Card.actions state
            |> List.choose (cardActionToGameAction state fieldMonster.Card))

    let private updateMonsterInZone
        (state: GameState)
        (player: PlayerId)
        (zones: PlayerZones)
        (zoneIndex: int)
        (monster: FieldMonster)
        : GameState =
        let updatedMonsterZones =
            zones.MonsterZones |> List.mapi (fun i existing -> if i = zoneIndex then Some monster else existing)

        let updatedZones = { zones with MonsterZones = updatedMonsterZones }

        { state with Zones = state.Zones |> Map.add player updatedZones }

    let private applyLifePointDamage (state: GameState) (player: PlayerId) (amount: int) : GameState =
        let current = state.LifePoints.[player]
        { state with LifePoints = state.LifePoints |> Map.add player (current - amount) }

    let private opponentHasMonsters (state: GameState) =
        let opponent = opponentOf state.ActivePlayer
        state.Zones.[opponent].MonsterZones |> List.exists Option.isSome

    let private checkLifePointGameOver (state: GameState) : GameState =
        state.LifePoints
        |> Map.toList
        |> List.tryFind (fun (_, lifePoints) -> lifePoints <= 0)
        |> function
            | None -> state
            | Some (loser, _) ->
                let winner = opponentOf loser
                { state with GameOver = Some (winner, LifePointsDepleted loser) }

    let private sendMonsterToGraveyard (state: GameState) (cardId: CardId) : GameState =
        match GameQueriesImpl.findFieldMonsterByCardId state cardId with
        | None -> state
        | Some (player, zoneIndex, monster) ->
            let zones = state.Zones.[player]

            let updatedMonsterZones =
                zones.MonsterZones
                |> List.mapi (fun index existing -> if index = zoneIndex then None else existing)

            let updatedZones = {
                zones with
                    MonsterZones = updatedMonsterZones
                    Graveyard = monster.Card :: zones.Graveyard
            }

            { state with Zones = state.Zones |> Map.add player updatedZones }

    // Event order matters for battle resolution: DeclaredAttack must precede Destroyed / LifePointsLost
    // from the same attack so flip-and-calc uses the updated defender position.
    let private applyEvent (state: GameState) (event: GameEvent) : GameState =
        match event with
        | Summoned (cardId, zoneIndex) ->
            let player = state.ActivePlayer
            let zones = state.Zones.[player]

            match zones.Hand |> List.tryFind (fun card -> card.id = cardId) with
            | None -> state
            | Some card ->
                let fieldMonster = {
                    Card = card
                    Position = FaceUpAttack
                    SummonedOnTurn = state.TurnNumber
                    PositionChangedOnTurn = None
                    AttackedOnTurn = None
                }

                let updatedMonsterZones =
                    zones.MonsterZones
                    |> List.mapi (fun index existing -> if index = zoneIndex then Some fieldMonster else existing)

                let updatedZones = {
                    zones with
                        Hand = zones.Hand |> List.filter (fun c -> c.id <> cardId)
                        MonsterZones = updatedMonsterZones
                        NormalSummonOnTurn = Some state.TurnNumber
                }

                { state with Zones = state.Zones |> Map.add player updatedZones }

        | Set (cardId, zoneIndex) ->
            let player = state.ActivePlayer
            let zones = state.Zones.[player]

            match zones.Hand |> List.tryFind (fun card -> card.id = cardId) with
            | None -> state
            | Some card ->
                let fieldMonster = {
                    Card = card
                    Position = FaceDownDefense
                    SummonedOnTurn = state.TurnNumber
                    PositionChangedOnTurn = None
                    AttackedOnTurn = None
                }

                let updatedMonsterZones =
                    zones.MonsterZones
                    |> List.mapi (fun index existing -> if index = zoneIndex then Some fieldMonster else existing)

                let updatedZones = {
                    zones with
                        Hand = zones.Hand |> List.filter (fun c -> c.id <> cardId)
                        MonsterZones = updatedMonsterZones
                        NormalSummonOnTurn = Some state.TurnNumber
                }

                { state with Zones = state.Zones |> Map.add player updatedZones }

        | Flipped cardId ->
            match GameQueriesImpl.findFieldMonsterByCardId state cardId with
            | None -> state
            | Some (player, zoneIndex, monster) ->
                let zones = state.Zones.[player]

                let updatedMonster = {
                    monster with
                        Position = FaceUpAttack
                        PositionChangedOnTurn = Some state.TurnNumber
                }

                updateMonsterInZone state player zones zoneIndex updatedMonster

        | ChangedPosition cardId ->
            match GameQueriesImpl.findFieldMonsterByCardId state cardId with
            | None -> state
            | Some (player, zoneIndex, monster) ->
                let zones = state.Zones.[player]

                let newPosition =
                    match monster.Position with
                    | FaceUpAttack -> FaceUpDefense
                    | FaceUpDefense -> FaceUpAttack
                    | FaceDownDefense -> monster.Position

                let updatedMonster = {
                    monster with
                        Position = newPosition
                        PositionChangedOnTurn = Some state.TurnNumber
                }

                updateMonsterInZone state player zones zoneIndex updatedMonster

        | DeclaredAttack (attackerCardId, target) ->
            let stateAfterAttacker =
                match GameQueriesImpl.findFieldMonsterByCardId state attackerCardId with
                | None -> state
                | Some (player, zoneIndex, monster) ->
                    let zones = state.Zones.[player]
                    let updated = { monster with AttackedOnTurn = Some state.TurnNumber }
                    updateMonsterInZone state player zones zoneIndex updated

            match target with
            | Direct -> stateAfterAttacker
            | AttackTarget.Monster defenderCardId ->
                match GameQueriesImpl.findFieldMonsterByCardId stateAfterAttacker defenderCardId with
                | None -> stateAfterAttacker
                | Some (player, zoneIndex, defender) when defender.Position = FaceDownDefense ->
                    let zones = stateAfterAttacker.Zones.[player]
                    let flipped = { defender with Position = FaceUpDefense }
                    updateMonsterInZone stateAfterAttacker player zones zoneIndex flipped
                | Some _ -> stateAfterAttacker

        | Tributed cardId -> sendMonsterToGraveyard state cardId

        | Destroyed cardId -> sendMonsterToGraveyard state cardId

        | LifePointsLost (player, amount) ->
            applyLifePointDamage state player amount

    let private foldEvents (state: GameState) (events: Events) : GameState =
        events
        |> List.fold applyEvent state
        |> checkLifePointGameOver

    let private handleCardApplyResult
        (state: GameState)
        (result: Result<ActionResolution, GameError>)
        : Result<GameState, GameError> =
        result
        |> Result.map (function
            | ActionResolution.AwaitingInput (events, choices, continueWith) ->
                { foldEvents state events with
                    PendingResolution = Some { choices = choices; continueWith = continueWith } }
            | ActionResolution.Resolved events ->
                { foldEvents state events with PendingResolution = None })

    let private applyCardActionFromHand
        (state: GameState)
        (handCardId: CardId)
        (cardAction: CardAction)
        : Result<GameState, GameError> =
        let zones = getActiveZones state

        match zones.Hand |> List.tryFind (fun card -> card.id = handCardId) with
        | None -> Error (CardNotInHand handCardId)
        | Some card ->
            card.apply state cardAction
            |> handleCardApplyResult state

    let private applyCardActionFromZone
        (state: GameState)
        (zoneIndex: int)
        (cardAction: CardAction)
        : Result<GameState, GameError> =
        if not (isValidZoneIndex zoneIndex) then
            Error (InvalidZoneIndex zoneIndex)
        else
            let zones = getActiveZones state

            match zones.MonsterZones.[zoneIndex] with
            | None -> Error (ZoneEmpty zoneIndex)
            | Some fieldMonster ->
                fieldMonster.Card.apply state cardAction
                |> handleCardApplyResult state

    let private fisherYatesShuffle (rng: System.Random) (items: 'a list) : 'a list =
        let arr = items |> List.toArray

        for i in arr.Length - 1 .. -1 .. 1 do
            let j = rng.Next(i + 1)
            let temp = arr.[i]
            arr.[i] <- arr.[j]
            arr.[j] <- temp

        arr |> Array.toList

    let createGame (rng: System.Random) (firstPlayer: PlayerId) (player1Deck: Card list) (player2Deck: Card list) : Result<GameState, SetupError> =
        let validateDeck playerId deck =
            let count = List.length deck
            if count < openingHandSize then
                Error (DeckTooSmall (playerId, openingHandSize, count))
            else
                Ok deck

        match validateDeck Player1 player1Deck with
        | Error e -> Error e
        | Ok _ ->
            match validateDeck Player2 player2Deck with
            | Error e -> Error e
            | Ok _ ->
                let p1Shuffled = fisherYatesShuffle rng (player1Deck |> List.map id)
                let p2Shuffled = fisherYatesShuffle rng (player2Deck |> List.map id)
                let p1Hand, p1Rest = List.splitAt openingHandSize p1Shuffled
                let p2Hand, p2Rest = List.splitAt openingHandSize p2Shuffled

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
                                  Graveyard = []
                                  NormalSummonOnTurn = None }
                            Player2,
                                { Deck = p2Rest
                                  Hand = p2Hand
                                  MonsterZones = emptyMonsterZones
                                  Graveyard = []
                                  NormalSummonOnTurn = None }
                        ]
                    LifePoints = initialLifePoints
                    GameOver = None
                    PendingResolution = None
                }

                Ok (advanceToMainPhase1 initialState)

    let private isMainPhase (phase: Phase) =
        phase = MainPhase1 || phase = MainPhase2

    let private mainPhaseActions (state: GameState) : GameAction list =
        aggregateMainPhaseCardActions state

    let private mainPhase1TransitionActions (state: GameState) : GameAction list =
        if state.TurnNumber = 1 then
            [ EnterEndPhase ]
        else
            [ EnterBattlePhase; EnterEndPhase ]

    let private battlePhaseTransitionActions = [ EnterMainPhase2; EnterEndPhase ]

    let private battlePhaseActions (state: GameState) : GameAction list =
        aggregateBattlePhaseCardActions state
        |> List.append battlePhaseTransitionActions

    let actions (state: GameState) : GameAction list =
        match state.GameOver with
        | Some _ -> []
        | None ->
            match state.PendingResolution with
            | Some pending -> pending.choices
            | None ->
                match state.Phase with
                | MainPhase1 ->
                    mainPhaseActions state
                    |> List.append (mainPhase1TransitionActions state)
                | MainPhase2 ->
                    mainPhaseActions state
                    |> List.append [ EnterEndPhase ]
                | BattlePhase -> battlePhaseActions state
                | DrawPhase | StandbyPhase | EndPhase -> []

    let apply (state: GameState) (action: GameAction) : Result<GameState, GameError> =
        if state.GameOver.IsSome then
            Error GameIsOver
        elif state.PendingResolution.IsSome then
            let pending = state.PendingResolution.Value

            if not (List.contains action pending.choices) then
                Error (ActionNotAvailable action)
            else
                pending.continueWith action
                |> handleCardApplyResult state
        else
            match action with
            | EnterEndPhase ->
                match state.Phase with
                | MainPhase1 | BattlePhase | MainPhase2 ->
                    let nextState =
                        { state with
                            ActivePlayer = opponentOf state.ActivePlayer
                            TurnNumber = state.TurnNumber + 1 }

                    Ok (advanceToMainPhase1 nextState)
                | _ -> Error (ActionNotAvailable action)
            | NormalSummon handCardId ->
                if not (isMainPhase state.Phase) then
                    Error (ActionNotAvailable action)
                else
                    applyCardActionFromHand state handCardId CardAction.DeclareNormalSummon
            | SetMonster handCardId ->
                if not (isMainPhase state.Phase) then
                    Error (ActionNotAvailable action)
                else
                    applyCardActionFromHand state handCardId CardAction.DeclareNormalSet
            | Tribute _ | SelectZone _ ->
                Error (ActionNotAvailable action)
            | FlipMonster zoneIndex ->
                if not (isMainPhase state.Phase) then
                    Error (ActionNotAvailable action)
                else
                    applyCardActionFromZone state zoneIndex CardAction.FlipSummon
            | ChangePosition zoneIndex ->
                if not (isMainPhase state.Phase) then
                    Error (ActionNotAvailable action)
                else
                    applyCardActionFromZone state zoneIndex CardAction.ChangePosition
            | EnterBattlePhase ->
                match state.Phase with
                | MainPhase1 when state.TurnNumber = 1 -> Error BattlePhaseNotAllowedOnTurnOne
                | MainPhase1 -> Ok { state with Phase = BattlePhase }
                | _ -> Error (ActionNotAvailable action)
            | EnterMainPhase2 ->
                match state.Phase with
                | BattlePhase -> Ok { state with Phase = MainPhase2 }
                | _ -> Error (ActionNotAvailable action)
            | Attack (attackerZone, target) ->
                if state.Phase <> BattlePhase then
                    Error (ActionNotAvailable action)
                elif not (isValidZoneIndex attackerZone) then
                    Error (InvalidZoneIndex attackerZone)
                else
                    let activeZones = getActiveZones state

                    match activeZones.MonsterZones.[attackerZone] with
                    | None -> Error (ZoneEmpty attackerZone)
                    | Some attacker ->
                        match target with
                        | Direct when opponentHasMonsters state -> Error DirectAttackNotAllowed
                        | _ ->
                            attacker.Card.apply state (CardAction.Attack target)
                            |> handleCardApplyResult state
