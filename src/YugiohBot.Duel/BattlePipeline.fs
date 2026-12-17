namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>Battle damage timing state machine (BDS1 automatic + BDS2).</summary>
module internal BattlePipeline =

    type Hooks = {
        FoldEvents: GameState -> Events -> Result<GameState, DuelError>
        ReplayDeferredBattleFlip: GameState -> CardId -> Result<GameState * bool, DuelError>
        CheckLifePointGameOver: GameState -> Result<GameState, DuelError>
    }

    let private opponentOf = DuelStateAccess.opponent

    let private attackContext attackerId target = {
        attackerId = attackerId
        target = target
    }

    let findDefender (state: GameState) (defenderCardId: CardId) : Result<Board.FieldMonster, DuelError> =
        let playerTurn = state.PlayerTurn
        let defenderPlayer = opponentOf playerTurn

        match BoardQueries.findCardLocation (DuelStateAccess.boardOfGameState state) defenderCardId with
        | Some (BoardQueries.OnField (player, FieldZone.MonsterZone _)) when player = playerTurn ->
            Error (CannotAttackOwnMonster defenderCardId)
        | Some (BoardQueries.OnField (player, FieldZone.MonsterZone _)) when player = defenderPlayer ->
            match
                (PlayerPair.get player state.Zones).MonsterZones
                |> ZoneRow.tryFind (fun monster -> monster.Card.id = defenderCardId)
            with
            | Some defender -> Ok defender
            | None -> Error (DefenderNotFound defenderCardId)
        | Some (BoardQueries.OnField (_, FieldZone.MonsterZone _)) -> Error (DefenderNotFound defenderCardId)
        | _ -> Error (DefenderNotFound defenderCardId)

    let private damageCalculationEvents
        (state: GameState)
        (attackerId: CardId)
        (target: AttackTarget)
        : Events =
        let activePlayer = state.PlayerTurn
        let defenderPlayer = opponentOf activePlayer

        match BoardQueries.findFieldMonsterByCardId (DuelStateAccess.boardOfGameState state) attackerId with
        | None -> []
        | Some (_, _, attacker) ->
            let atkA, _ = BoardQueries.monsterStats attacker

            match target with
            | Direct ->
                Board.lifePointsLost defenderPlayer atkA
            | AttackTarget.Monster defenderCardId ->
                match findDefender state defenderCardId with
                | Error _ -> []
                | Ok defender ->
                    match defender.Position with
                    | FaceUpAttack ->
                        let atkD, _ = BoardQueries.monsterStats defender

                        if atkA > atkD then
                            Board.lifePointsLost defenderPlayer (atkA - atkD)
                        elif atkA < atkD then
                            Board.lifePointsLost activePlayer (atkD - atkA)
                        else
                            []
                    | FaceUpDefense | FaceDownDefense ->
                        let _, defD = BoardQueries.monsterStats defender

                        if atkA > defD then
                            []
                        else
                            Board.lifePointsLost activePlayer (defD - atkA)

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

                match BoardQueries.findFieldMonsterByCardId (DuelStateAccess.boardOfGameState state) attackerId with
                | None -> [||]
                | Some (_, _, attacker) ->
                    let atkA, _ = BoardQueries.monsterStats attacker

                    match defender.Position with
                    | FaceUpAttack ->
                        let atkD, _ = BoardQueries.monsterStats defender

                        if atkA > atkD then
                            [| defenderId |]
                        elif atkA < atkD then
                            [| attackerId |]
                        else
                            [| defenderId; attackerId |]
                    | FaceUpDefense | FaceDownDefense ->
                        let _, defD = BoardQueries.monsterStats defender

                        if atkA > defD then
                            [| defenderId |]
                        else
                            [||]

    let private flipEventsBeforeCalculation
        (state: GameState)
        (target: AttackTarget)
        : Events =
        match target with
        | Direct -> []
        | AttackTarget.Monster defenderCardId ->
            match findDefender state defenderCardId with
            | Ok defender when defender.Position = FaceDownDefense -> [ Flipped defenderCardId ]
            | _ -> []

    let private restorePlayerTurnAnsweringPlayer (state: GameState) : GameState =
        if state.AnsweringPlayer <> state.PlayerTurn then
            { state with AnsweringPlayer = state.PlayerTurn }
        else
            state

    /// The monsters marked for battle destruction at damage calculation that are still on the field.
    /// A battle flip effect resolves between damage calculation and the End of the Damage Step, so it
    /// may already have sent one of them (for example the flipped monster itself) to the graveyard.
    let private stillOnField (state: GameState) (destroyed: CardId[]) : CardId[] =
        let board = DuelStateAccess.boardOfGameState state

        destroyed
        |> Array.filter (fun cardId -> (BoardQueries.findFieldMonsterByCardId board cardId).IsSome)

    let private finishDamageStep
        (hooks: Hooks)
        (state: GameState)
        (ctx: AttackContext)
        (markedForDestruction: CardId[])
        : Result<GameState, DuelError> =
        let clearPending (s: GameState) =
            { s with
                PendingResolution = None
                AnsweringPlayer = s.PlayerTurn }

        let destroyed = stillOnField state markedForDestruction

        hooks.FoldEvents state [ EnterEndOfDamageStep (ctx, destroyed) ]
        |> Result.bind (fun stateAtEnd ->
            destroyed
            |> Array.fold
                (fun acc cardId -> acc |> Result.bind (fun current -> hooks.FoldEvents current [ Destroyed cardId ]))
                (Ok stateAtEnd)
            |> Result.bind hooks.CheckLifePointGameOver)
        |> Result.bind (fun stateAfterDestroy ->
            // Finish automatic Damage Step work, then stop when the duel is over
            // (mirror chain-resolve GameOver abort — no idle Battle play).
            if stateAfterDestroy.GameOver.IsSome then
                Ok (clearPending stateAfterDestroy)
            else
                hooks.FoldEvents stateAfterDestroy [ EnterBattleStep ]
                |> Result.map clearPending)

    /// <summary>BDS2: flip/trigger checkpoint then End of Damage Step destructions → idle Battle Step.</summary>
    let private runBds2
        (hooks: Hooks)
        (state: GameState)
        (attackerId: CardId)
        (target: AttackTarget)
        (flipped: CardId option)
        (destroyed: CardId[])
        : Result<GameState, DuelError> =
        let ctx = attackContext attackerId target

        match flipped with
        | None ->
            finishDamageStep hooks state ctx destroyed
        | Some cardId ->
            hooks.ReplayDeferredBattleFlip state cardId
            |> Result.bind (fun (stateAfterFlip, paused) ->
                if paused then
                    hooks.FoldEvents
                        stateAfterFlip
                        [ EnterAfterDamageCalculation (ctx, flipped, destroyed) ]
                else
                    finishDamageStep
                        hooks
                        (restorePlayerTurnAnsweringPlayer stateAfterFlip)
                        ctx
                        destroyed)

    /// <summary>
    /// BDS1 automatic sub-steps (no fast windows), then BDS2.
    /// <c>DeclaredAttack</c> is emitted at BB1 before this pipeline.
    /// </summary>
    let runDamageTimingPipeline
        (hooks: Hooks)
        (state: GameState)
        (attackerId: CardId)
        (target: AttackTarget)
        : Result<GameState, DuelError> =
        let ctx = attackContext attackerId target

        hooks.FoldEvents state [ EnterStartOfDamageStep ctx ]
        |> Result.bind (fun stateStart ->
            hooks.FoldEvents stateStart [ EnterBeforeDamageCalculation ctx ])
        |> Result.bind (fun stateBefore ->
            let flipEvents = flipEventsBeforeCalculation stateBefore target

            (if List.isEmpty flipEvents then Ok stateBefore else hooks.FoldEvents stateBefore flipEvents)
            |> Result.map (fun stateAfterFlipEvents ->
                let flipped =
                    flipEvents
                    |> List.tryPick (function
                        | Flipped id -> Some id
                        | _ -> None)

                (stateAfterFlipEvents, flipped)))
        |> Result.bind (fun (stateAfterFlipEvents, flipped) ->
            hooks.FoldEvents stateAfterFlipEvents [ EnterDamageCalculation (ctx, flipped) ]
            |> Result.map (fun stateAtCalc -> (stateAtCalc, flipped)))
        |> Result.bind (fun (stateAtCalc, flipped) ->
            let damageEvents = damageCalculationEvents stateAtCalc attackerId target

            (if List.isEmpty damageEvents then Ok stateAtCalc else hooks.FoldEvents stateAtCalc damageEvents)
            |> Result.map (fun stateAfterDamage ->
                let destroyed = endStepDestroyed stateAfterDamage attackerId target
                (stateAfterDamage, flipped, destroyed)))
        |> Result.bind (fun (stateAfterDamage, flipped, destroyed) ->
            hooks.FoldEvents stateAfterDamage [ EnterAfterDamageCalculation (ctx, flipped, destroyed) ]
            |> Result.bind (fun stateAfter -> runBds2 hooks stateAfter attackerId target flipped destroyed))

    let tryResumeBattleDamage (hooks: Hooks) (state: GameState) : Result<GameState, DuelError> =
        match state.PendingResolution, state.Phase with
        | None, BattlePhase (BattleStep.Damage (ctx, DamageTiming.AfterDamageCalculation (_, destroyed))) ->
            finishDamageStep
                hooks
                (restorePlayerTurnAnsweringPlayer state)
                ctx
                destroyed
        | _ -> Ok state
