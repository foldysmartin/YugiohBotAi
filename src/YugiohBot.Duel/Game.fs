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

    let private attackContext attackerId target = {
        attackerId = attackerId
        target = target
    }

    let private withDamagePhase state attackerId target timing =
        { state with
            Phase = BattlePhase (Damage (attackContext attackerId target, timing)) }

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

    let private getPlayerTurnZones (state: GameState) =
        GameQueriesImpl.playerTurnZones state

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
        let opponent = opponentOf state.PlayerTurn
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

        | FlipSummoned cardId ->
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

        | Flipped cardId ->
            match GameQueriesImpl.findFieldMonsterByCardId state cardId with
            | None -> state
            | Some (player, zoneIndex, monster) ->
                let zones = state.Zones.[player]

                let updatedMonster = { monster with Position = FaceUpDefense }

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

        | DeclaredAttack (attackerCardId, _) ->
            match GameQueriesImpl.findFieldMonsterByCardId state attackerCardId with
            | None -> state
            | Some (player, zoneIndex, monster) ->
                let zones = state.Zones.[player]
                let updated = { monster with AttackedOnTurn = Some state.TurnNumber }
                updateMonsterInZone state player zones zoneIndex updated

        | Tributed cardId -> sendMonsterToGraveyard state cardId

        | Destroyed cardId -> sendMonsterToGraveyard state cardId

        | LifePointsLost (player, amount) ->
            applyLifePointDamage state player amount

        | LookedAtDeck (player, cardIds) ->
            let zones = state.Zones.[player]
            let count = List.length cardIds

            if count = 0 || List.length zones.Deck < count then
                state
            else
                let lookedCards, restDeck = List.splitAt count zones.Deck

                { state with
                    Zones = state.Zones |> Map.add player { zones with Deck = restDeck }
                    AdditionalVisibility =
                        Some {
                            lookedCards = lookedCards
                            visibleTo = player
                        } }

        | PlacedOnDeckTop cardId ->
            let player = state.ActivePlayer
            let zones = state.Zones.[player]

            match state.AdditionalVisibility with
            | None -> state
            | Some visibility ->
                match visibility.lookedCards |> List.tryFind (fun card -> card.id = cardId) with
                | None -> state
                | Some card ->
                    let remainingLooked =
                        visibility.lookedCards |> List.filter (fun c -> c.id <> cardId)

                    let updatedVisibility =
                        if List.isEmpty remainingLooked then
                            None
                        else
                            Some { visibility with lookedCards = remainingLooked }

                    { state with
                        Zones =
                            state.Zones
                            |> Map.add player { zones with Deck = card :: zones.Deck }
                        AdditionalVisibility = updatedVisibility }

    let private foldEvents (state: GameState) (events: Events) : GameState =
        events
        |> List.fold applyEvent state
        |> checkLifePointGameOver

    let private aggregateMainPhaseActions (state: GameState) : GameAction list =
        let zones = getPlayerTurnZones state

        let fromHand =
            zones.Hand
            |> List.collect (fun card ->
                [
                    if card.canNormalSummon state then NormalSummon card.id
                    if card.canNormalSet state then SetMonster card.id
                ])

        let fromField =
            zones.MonsterZones
            |> List.mapi (fun zoneIndex fieldMonster ->
                fieldMonster
                |> Option.toList
                |> List.collect (fun fieldMonster ->
                    let card = fieldMonster.Card

                    [
                        if card.canFlipSummon state then FlipMonster zoneIndex
                        if card.canChangePosition state then ChangePosition zoneIndex
                    ]))
            |> List.concat

        fromHand @ fromField

    let private enumerateAttackTargets (state: GameState) (card: Card) (zoneIndex: int) : GameAction list =
        if not (card.canAttack state) then
            []
        else
            let opponent = opponentOf state.PlayerTurn
            let opponentZones = state.Zones.[opponent]

            let opponentMonsters =
                opponentZones.MonsterZones
                |> List.choose id
                |> List.map (fun monster -> monster.Card.id)

            let monsterTargets =
                opponentMonsters
                |> List.map (fun defenderCardId ->
                    Attack (zoneIndex, AttackTarget.Monster defenderCardId))

            let directTarget =
                if List.isEmpty opponentMonsters then
                    [ Attack (zoneIndex, Direct) ]
                else
                    []

            monsterTargets @ directTarget

    let private aggregateBattlePhaseActions (state: GameState) : GameAction list =
        let zones = getPlayerTurnZones state

        zones.MonsterZones
        |> List.mapi (fun zoneIndex fieldMonster ->
            fieldMonster
            |> Option.toList
            |> List.collect (fun fieldMonster ->
                enumerateAttackTargets state fieldMonster.Card zoneIndex))
        |> List.concat

    let private findDefender (state: GameState) (defenderCardId: CardId) : Result<FieldMonster, GameError> =
        let playerTurn = state.PlayerTurn
        let defenderPlayer = opponentOf playerTurn

        match GameQueriesImpl.findCardLocation state defenderCardId with
        | InMonsterZone (player, _) when player = playerTurn ->
            Error (CannotAttackOwnMonster defenderCardId)
        | InMonsterZone (player, zoneIndex) when player = defenderPlayer ->
            match state.Zones.[player].MonsterZones.[zoneIndex] with
            | Some defender -> Ok defender
            | None -> Error (DefenderNotFound defenderCardId)
        | InMonsterZone _ -> Error (DefenderNotFound defenderCardId)
        | _ -> Error (DefenderNotFound defenderCardId)

    let private damageCalculationEvents
        (state: GameState)
        (attackerId: CardId)
        (target: AttackTarget)
        : Events =
        let activePlayer = state.PlayerTurn
        let defenderPlayer = opponentOf activePlayer

        match GameQueriesImpl.findFieldMonsterByCardId state attackerId with
        | None -> []
        | Some (_, _, attacker) ->
            let atkA, _ = GameQueriesImpl.monsterStats attacker

            match target with
            | Direct ->
                [ LifePointsLost (defenderPlayer, atkA) ]
            | AttackTarget.Monster defenderCardId ->
                match findDefender state defenderCardId with
                | Error _ -> []
                | Ok defender ->
                    match defender.Position with
                    | FaceUpAttack ->
                        let atkD, _ = GameQueriesImpl.monsterStats defender

                        if atkA > atkD then
                            [ LifePointsLost (defenderPlayer, atkA - atkD) ]
                        elif atkA < atkD then
                            [ LifePointsLost (activePlayer, atkD - atkA) ]
                        else
                            []
                    | FaceUpDefense | FaceDownDefense ->
                        let _, defD = GameQueriesImpl.monsterStats defender

                        if atkA > defD then
                            []
                        else
                            [ LifePointsLost (activePlayer, defD - atkA) ]

    let private endStepDestroyed
        (state: GameState)
        (attackerId: CardId)
        (target: AttackTarget)
        : CardId[] =
        match target with
        | Direct -> [||]
        | AttackTarget.Monster defenderCardId ->
            match findDefender state defenderCardId with
            | Error _ -> [||]
            | Ok defender ->
                let defenderId = defender.Card.id

                match GameQueriesImpl.findFieldMonsterByCardId state attackerId with
                | None -> [||]
                | Some (_, _, attacker) ->
                    let atkA, _ = GameQueriesImpl.monsterStats attacker

                    match defender.Position with
                    | FaceUpAttack ->
                        let atkD, _ = GameQueriesImpl.monsterStats defender

                        if atkA > atkD then
                            [| defenderId |]
                        elif atkA < atkD then
                            [| attackerId |]
                        else
                            [| defenderId; attackerId |]
                    | FaceUpDefense | FaceDownDefense ->
                        let _, defD = GameQueriesImpl.monsterStats defender

                        if atkA > defD then
                            [| defenderId |]
                        else
                            [||]

    let private eventsForDamageTiming
        (state: GameState)
        (attackerId: CardId)
        (target: AttackTarget)
        (timing: DamageTiming)
        : Events =
        match timing with
        | DamageTiming.Start -> [ DeclaredAttack (attackerId, target) ]
        | DamageTiming.BeforeDamageCalculation ->
            match target with
            | Direct -> []
            | AttackTarget.Monster defenderCardId ->
                match findDefender state defenderCardId with
                | Ok defender when defender.Position = FaceDownDefense -> [ Flipped defenderCardId ]
                | _ -> []
        | DamageTiming.DamageCalculation _ ->
            damageCalculationEvents state attackerId target
        | DamageTiming.AfterDamageCalculation _ -> []
        | DamageTiming.End destroyed ->
            destroyed |> Array.map Destroyed |> Array.toList

    let private handleFlipResult (state: GameState) (result: Result<ActionResolution, GameError>) : Result<GameState, GameError> =
        result
        |> Result.map (function
            | ActionResolution.AwaitingInput (events, choices, continueWith) ->
                { foldEvents state events with
                    PendingResolution = Some { choices = choices; continueWith = continueWith } }
            | ActionResolution.Resolved events ->
                foldEvents state events)

    let private runResolveFlip (state: GameState) (card: Card) : Result<GameState, GameError> =
        match GameQueriesImpl.findCardLocation state card.id with
        | InMonsterZone (owner, _) ->
            let stateAfterSwitch =
                if owner <> state.PlayerTurn then
                    { state with ActivePlayer = owner }
                else
                    state

            card.resolveFlip stateAfterSwitch
            |> handleFlipResult stateAfterSwitch
        | _ -> Ok state

    let private restorePlayerTurnActivePlayer (state: GameState) : GameState =
        if state.ActivePlayer <> state.PlayerTurn then
            { state with ActivePlayer = state.PlayerTurn }
        else
            state

    let rec private runDamageTimingPipeline
        (state: GameState)
        (attackerId: CardId)
        (target: AttackTarget)
        (timing: DamageTiming)
        : GameState =
        match timing with
        | DamageTiming.Start ->
            let stateAt = withDamagePhase state attackerId target DamageTiming.Start
            let events = eventsForDamageTiming stateAt attackerId target DamageTiming.Start
            let stateAfter = if List.isEmpty events then stateAt else foldEvents stateAt events
            runDamageTimingPipeline stateAfter attackerId target DamageTiming.BeforeDamageCalculation

        | DamageTiming.BeforeDamageCalculation ->
            let stateAt = withDamagePhase state attackerId target DamageTiming.BeforeDamageCalculation
            let events = eventsForDamageTiming stateAt attackerId target DamageTiming.BeforeDamageCalculation
            let stateAfter = if List.isEmpty events then stateAt else foldEvents stateAt events

            let flipped =
                events
                |> List.tryPick (function
                    | Flipped id -> Some id
                    | _ -> None)

            runDamageTimingPipeline stateAfter attackerId target (DamageTiming.DamageCalculation flipped)

        | DamageTiming.DamageCalculation flipped ->
            let stateAt = withDamagePhase state attackerId target (DamageTiming.DamageCalculation flipped)
            let events = eventsForDamageTiming stateAt attackerId target (DamageTiming.DamageCalculation flipped)
            let stateAfter = if List.isEmpty events then stateAt else foldEvents stateAt events
            let destroyed = endStepDestroyed stateAfter attackerId target
            runDamageTimingPipeline stateAfter attackerId target (DamageTiming.AfterDamageCalculation (flipped, destroyed))

        | DamageTiming.AfterDamageCalculation (flipped, destroyed) ->
            let stateAt = withDamagePhase state attackerId target (DamageTiming.AfterDamageCalculation (flipped, destroyed))
            runAfterDamageCalculationResolveFlip stateAt attackerId target flipped destroyed

        | DamageTiming.End destroyed ->
            let stateAt = withDamagePhase state attackerId target (DamageTiming.End destroyed)
            let events = eventsForDamageTiming stateAt attackerId target (DamageTiming.End destroyed)
            let stateAfter =
                if List.isEmpty events then stateAt
                else foldEvents stateAt events

            { stateAfter with Phase = BattlePhase BattleStep.Battle }

    and private runAfterDamageCalculationResolveFlip
        (state: GameState)
        (attackerId: CardId)
        (target: AttackTarget)
        (flipped: CardId option)
        (destroyed: CardId[])
        : GameState =
        match flipped with
        | None -> runDamageTimingPipeline state attackerId target (DamageTiming.End destroyed)
        | Some cardId ->
            match GameQueriesImpl.findFieldMonsterByCardId state cardId with
            | None -> runDamageTimingPipeline state attackerId target (DamageTiming.End destroyed)
            | Some (_, _, monster) ->
                match runResolveFlip state monster.Card with
                | Ok next when next.PendingResolution.IsSome ->
                    { next with
                        Phase =
                            BattlePhase (
                                BattleStep.Damage (
                                    { attackerId = attackerId; target = target },
                                    DamageTiming.AfterDamageCalculation (flipped, destroyed)
                                )
                            ) }
                | Ok next ->
                    runDamageTimingPipeline
                        (restorePlayerTurnActivePlayer next)
                        attackerId
                        target
                        (DamageTiming.End destroyed)
                | Error _ -> runDamageTimingPipeline state attackerId target (DamageTiming.End destroyed)

    let private tryResumeBattleDamage (state: GameState) : GameState =
        match state.PendingResolution, state.Phase with
        | None, BattlePhase (BattleStep.Damage (ctx, DamageTiming.AfterDamageCalculation (_, destroyed))) ->
            runDamageTimingPipeline
                (restorePlayerTurnActivePlayer state)
                ctx.attackerId
                ctx.target
                (DamageTiming.End destroyed)
        | _ -> state

    let private resolveAttack
        (state: GameState)
        (attackerZone: int)
        (target: AttackTarget)
        : Result<GameState, GameError> =
        if state.Phase <> BattlePhase BattleStep.Battle then
            Error (ActionNotAvailable (Attack (attackerZone, target)))
        elif not (isValidZoneIndex attackerZone) then
            Error (InvalidZoneIndex attackerZone)
        else
            let zones = getPlayerTurnZones state

            match zones.MonsterZones.[attackerZone] with
            | None -> Error (ZoneEmpty attackerZone)
            | Some attacker ->
                if attacker.Position <> FaceUpAttack then
                    Error (AttackerNotInAttackPosition attackerZone)
                elif attacker.AttackedOnTurn = Some state.TurnNumber then
                    Error (MonsterAlreadyAttacked attackerZone)
                elif not (attacker.Card.canAttack state) then
                    Error (ActionNotAvailable (Attack (attackerZone, target)))
                else
                    match target with
                    | Direct when opponentHasMonsters state -> Error DirectAttackNotAllowed
                    | AttackTarget.Monster defenderCardId ->
                        match findDefender state defenderCardId with
                        | Error e -> Error e
                        | Ok _ -> Ok (runDamageTimingPipeline state attacker.Card.id target DamageTiming.Start)
                    | Direct -> Ok (runDamageTimingPipeline state attacker.Card.id target DamageTiming.Start)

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
                { foldEvents state events with PendingResolution = None }
                |> tryResumeBattleDamage)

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
                    PlayerTurn = firstPlayer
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
                    AdditionalVisibility = None
                }

                Ok (advanceToMainPhase1 initialState)

    let private isMainPhase (phase: Phase) =
        phase = MainPhase1 || phase = MainPhase2

    let private canPerformMainPhaseAction (state: GameState) =
        isMainPhase state.Phase && not (GameQueriesImpl.isBattlePhase state)

    let private mainPhaseActions (state: GameState) : GameAction list =
        aggregateMainPhaseActions state

    let private mainPhase1TransitionActions (state: GameState) : GameAction list =
        if state.TurnNumber = 1 then
            [ EnterEndPhase ]
        else
            [ EnterBattlePhase; EnterEndPhase ]

    let private battlePhaseTransitionActions = [ EnterMainPhase2; EnterEndPhase ]

    let private battlePhaseActions (state: GameState) : GameAction list =
        match state.Phase with
        | BattlePhase BattleStep.Battle ->
            aggregateBattlePhaseActions state
            |> List.append battlePhaseTransitionActions
        | _ -> []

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
                | BattlePhase BattleStep.Battle -> battlePhaseActions state
                | BattlePhase _ -> []
                | DrawPhase | StandbyPhase | EndPhase -> []

    let apply (state: GameState) (action: GameAction) : Result<GameState, GameError> =
        if state.GameOver.IsSome then
            Error GameIsOver
        elif state.PendingResolution.IsSome then
            let pending = state.PendingResolution.Value

            if not (List.contains action pending.choices) then
                match action with
                | PlaceDeckCard cardId -> Error (InvalidPlacedOnDeckTop cardId)
                | _ -> Error (ActionNotAvailable action)
            else
                pending.continueWith action
                |> handleCardApplyResult state
        else
            match action with
            | EnterEndPhase ->
                match state.Phase with
                | MainPhase1 | MainPhase2 | BattlePhase BattleStep.Battle ->
                    let nextPlayer = opponentOf state.PlayerTurn

                    let nextState =
                        { state with
                            PlayerTurn = nextPlayer
                            ActivePlayer = nextPlayer
                            TurnNumber = state.TurnNumber + 1 }

                    Ok (advanceToMainPhase1 nextState)
                | BattlePhase (BattleStep.Damage _) | BattlePhase BattleStep.Start | BattlePhase BattleStep.End ->
                    Error (ActionNotAvailable action)
                | _ -> Error (ActionNotAvailable action)
            | NormalSummon handCardId ->
                if not (canPerformMainPhaseAction state) then
                    Error (ActionNotAvailable action)
                else
                    let zones = getPlayerTurnZones state

                    match zones.Hand |> List.tryFind (fun card -> card.id = handCardId) with
                    | None -> Error (CardNotInHand handCardId)
                    | Some handCard ->
                        handCard.normalSummon state
                        |> handleCardApplyResult state
            | SetMonster handCardId ->
                if not (canPerformMainPhaseAction state) then
                    Error (ActionNotAvailable action)
                else
                    let zones = getPlayerTurnZones state

                    match zones.Hand |> List.tryFind (fun card -> card.id = handCardId) with
                    | None -> Error (CardNotInHand handCardId)
                    | Some handCard ->
                        handCard.normalSet state
                        |> handleCardApplyResult state
            | Tribute _ | SelectZone _ ->
                Error (ActionNotAvailable action)
            | FlipMonster zoneIndex ->
                if not (canPerformMainPhaseAction state) then
                    Error (ActionNotAvailable action)
                elif not (isValidZoneIndex zoneIndex) then
                    Error (InvalidZoneIndex zoneIndex)
                else
                    let zones = getPlayerTurnZones state

                    match zones.MonsterZones.[zoneIndex] with
                    | None -> Error (ZoneEmpty zoneIndex)
                    | Some fieldMonster ->
                        fieldMonster.Card.flipSummon state
                        |> handleCardApplyResult state
                        |> Result.bind (fun stateAfterFlip ->
                            runResolveFlip stateAfterFlip fieldMonster.Card)
            | ChangePosition zoneIndex ->
                if not (canPerformMainPhaseAction state) then
                    Error (ActionNotAvailable action)
                elif not (isValidZoneIndex zoneIndex) then
                    Error (InvalidZoneIndex zoneIndex)
                else
                    let zones = getPlayerTurnZones state

                    match zones.MonsterZones.[zoneIndex] with
                    | None -> Error (ZoneEmpty zoneIndex)
                    | Some fieldMonster ->
                        fieldMonster.Card.changePosition state
                        |> handleCardApplyResult state
            | EnterBattlePhase ->
                match state.Phase with
                | MainPhase1 when state.TurnNumber = 1 -> Error BattlePhaseNotAllowedOnTurnOne
                | MainPhase1 -> Ok { state with Phase = BattlePhase BattleStep.Battle }
                | _ -> Error (ActionNotAvailable action)
            | EnterMainPhase2 ->
                match state.Phase with
                | BattlePhase BattleStep.Battle -> Ok { state with Phase = MainPhase2 }
                | BattlePhase (BattleStep.Damage _) | BattlePhase BattleStep.Start | BattlePhase BattleStep.End ->
                    Error (ActionNotAvailable action)
                | _ -> Error (ActionNotAvailable action)
            | PlaceDeckCard cardId ->
                Error (ActionNotAvailable (PlaceDeckCard cardId))
            | Attack (attackerZone, target) ->
                resolveAttack state attackerZone target
