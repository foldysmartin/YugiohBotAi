namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>Battle damage timing state machine (Start through End).</summary>
module internal BattlePipeline =

    type Hooks = {
        FoldEvents: GameState -> Events -> GameState
        ReplayDeferredBattleFlip: GameState -> CardId -> GameState * bool
        CheckLifePointGameOver: GameState -> GameState
    }

    let private opponentOf = DuelStateAccess.opponent

    let private attackContext attackerId target = {
        attackerId = attackerId
        target = target
    }

    let private withDamagePhase hooks state attackerId target timing =
        hooks.FoldEvents state [ PhaseChanged (BattlePhase (Damage (attackContext attackerId target, timing))) ]

    let findDefender (state: GameState) (defenderCardId: CardId) : Result<Board.FieldMonster, DuelError> =
        let playerTurn = state.PlayerTurn
        let defenderPlayer = opponentOf playerTurn

        match BoardQueries.findCardLocation (DuelStateAccess.boardOfGameState state) defenderCardId with
        | Some (BoardQueries.OnField (player, FieldZone.MonsterZone _)) when player = playerTurn ->
            Error (CannotAttackOwnMonster defenderCardId)
        | Some (BoardQueries.OnField (player, FieldZone.MonsterZone zoneIndex)) when player = defenderPlayer ->
            match state.Zones.[player].MonsterZones.[zoneIndex] with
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
                [ LifePointsLost (defenderPlayer, atkA) ]
            | AttackTarget.Monster defenderCardId ->
                match findDefender state defenderCardId with
                | Error _ -> []
                | Ok defender ->
                    match defender.Position with
                    | FaceUpAttack ->
                        let atkD, _ = BoardQueries.monsterStats defender

                        if atkA > atkD then
                            [ LifePointsLost (defenderPlayer, atkA - atkD) ]
                        elif atkA < atkD then
                            [ LifePointsLost (activePlayer, atkD - atkA) ]
                        else
                            []
                    | FaceUpDefense | FaceDownDefense ->
                        let _, defD = BoardQueries.monsterStats defender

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
        | DamageTiming.End _ -> []

    let private restorePlayerTurnAnsweringPlayer (state: GameState) : GameState =
        if state.AnsweringPlayer <> state.PlayerTurn then
            { state with AnsweringPlayer = state.PlayerTurn }
        else
            state

    let rec runDamageTimingPipeline
        (hooks: Hooks)
        (state: GameState)
        (attackerId: CardId)
        (target: AttackTarget)
        (timing: DamageTiming)
        : GameState =
        match timing with
        | DamageTiming.Start ->
            let stateAt = withDamagePhase hooks state attackerId target DamageTiming.Start
            let events = eventsForDamageTiming stateAt attackerId target DamageTiming.Start
            let stateAfter = if List.isEmpty events then stateAt else hooks.FoldEvents stateAt events
            runDamageTimingPipeline hooks stateAfter attackerId target DamageTiming.BeforeDamageCalculation

        | DamageTiming.BeforeDamageCalculation ->
            let stateAt = withDamagePhase hooks state attackerId target DamageTiming.BeforeDamageCalculation
            let events = eventsForDamageTiming stateAt attackerId target DamageTiming.BeforeDamageCalculation
            let stateAfter = if List.isEmpty events then stateAt else hooks.FoldEvents stateAt events

            let flipped =
                events
                |> List.tryPick (function
                    | Flipped id -> Some id
                    | _ -> None)

            runDamageTimingPipeline hooks stateAfter attackerId target (DamageTiming.DamageCalculation flipped)

        | DamageTiming.DamageCalculation flipped ->
            let stateAt = withDamagePhase hooks state attackerId target (DamageTiming.DamageCalculation flipped)
            let events = eventsForDamageTiming stateAt attackerId target (DamageTiming.DamageCalculation flipped)
            let stateAfter = if List.isEmpty events then stateAt else hooks.FoldEvents stateAt events
            let destroyed = endStepDestroyed stateAfter attackerId target
            runDamageTimingPipeline hooks stateAfter attackerId target (DamageTiming.AfterDamageCalculation (flipped, destroyed))

        | DamageTiming.AfterDamageCalculation (flipped, destroyed) ->
            let stateAt =
                withDamagePhase hooks state attackerId target (DamageTiming.AfterDamageCalculation (flipped, destroyed))

            match flipped with
            | None ->
                runDamageTimingPipeline hooks stateAt attackerId target (DamageTiming.End destroyed)
            | Some cardId ->
                let stateAfterFlip, paused = hooks.ReplayDeferredBattleFlip stateAt cardId

                if paused then
                    hooks.FoldEvents
                        stateAfterFlip
                        [
                            PhaseChanged (
                                BattlePhase (
                                    BattleStep.Damage (
                                        { attackerId = attackerId; target = target },
                                        DamageTiming.AfterDamageCalculation (flipped, destroyed)
                                    )
                                )
                            )
                        ]
                else
                    runDamageTimingPipeline
                        hooks
                        (restorePlayerTurnAnsweringPlayer stateAfterFlip)
                        attackerId
                        target
                        (DamageTiming.End destroyed)

        | DamageTiming.End destroyed ->
            let stateAt = withDamagePhase hooks state attackerId target (DamageTiming.End destroyed)

            let stateAfter =
                destroyed
                |> Array.fold (fun current cardId -> hooks.FoldEvents current [ Destroyed cardId ]) stateAt
                |> hooks.CheckLifePointGameOver

            hooks.FoldEvents stateAfter [ PhaseChanged (BattlePhase BattleStep.Battle) ]

    let tryResumeBattleDamage (hooks: Hooks) (state: GameState) : GameState =
        match state.PendingResolution, state.Phase with
        | None, BattlePhase (BattleStep.Damage (ctx, DamageTiming.AfterDamageCalculation (_, destroyed))) ->
            runDamageTimingPipeline
                hooks
                (restorePlayerTurnAnsweringPlayer state)
                ctx.attackerId
                ctx.target
                (DamageTiming.End destroyed)
        | _ -> state
