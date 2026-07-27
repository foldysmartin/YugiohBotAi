namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>Battle damage timing state machine (BDS1 automatic + BDS2).</summary>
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

    let private finishDamageStep
        (hooks: Hooks)
        (state: GameState)
        (ctx: AttackContext)
        (destroyed: CardId[])
        : GameState =
        let stateAtEnd =
            hooks.FoldEvents state [ EnterEndOfDamageStep (ctx, destroyed) ]

        let stateAfterDestroy =
            destroyed
            |> Array.fold (fun current cardId -> hooks.FoldEvents current [ Destroyed cardId ]) stateAtEnd
            |> hooks.CheckLifePointGameOver

        let afterBattle =
            hooks.FoldEvents stateAfterDestroy [ EnterBattleStep ]

        { afterBattle with
            PendingResolution = None
            AnsweringPlayer = afterBattle.PlayerTurn }

    /// <summary>BDS2: flip/trigger checkpoint then End of Damage Step destructions → idle Battle Step.</summary>
    let private runBds2
        (hooks: Hooks)
        (state: GameState)
        (attackerId: CardId)
        (target: AttackTarget)
        (flipped: CardId option)
        (destroyed: CardId[])
        : GameState =
        let ctx = attackContext attackerId target

        match flipped with
        | None ->
            finishDamageStep hooks state ctx destroyed
        | Some cardId ->
            let stateAfterFlip, paused = hooks.ReplayDeferredBattleFlip state cardId

            if paused then
                hooks.FoldEvents
                    stateAfterFlip
                    [ EnterAfterDamageCalculation (ctx, flipped, destroyed) ]
            else
                finishDamageStep
                    hooks
                    (restorePlayerTurnAnsweringPlayer stateAfterFlip)
                    ctx
                    destroyed

    /// <summary>
    /// BDS1 automatic sub-steps (no fast windows), then BDS2.
    /// <c>DeclaredAttack</c> is emitted at BB1 before this pipeline.
    /// </summary>
    let runDamageTimingPipeline
        (hooks: Hooks)
        (state: GameState)
        (attackerId: CardId)
        (target: AttackTarget)
        : GameState =
        let ctx = attackContext attackerId target

        let stateStart = hooks.FoldEvents state [ EnterStartOfDamageStep ctx ]
        let stateBefore = hooks.FoldEvents stateStart [ EnterBeforeDamageCalculation ctx ]
        let flipEvents = flipEventsBeforeCalculation stateBefore target

        let stateAfterFlipEvents =
            if List.isEmpty flipEvents then stateBefore else hooks.FoldEvents stateBefore flipEvents

        let flipped =
            flipEvents
            |> List.tryPick (function
                | Flipped id -> Some id
                | _ -> None)

        let stateAtCalc =
            hooks.FoldEvents stateAfterFlipEvents [ EnterDamageCalculation (ctx, flipped) ]

        let damageEvents = damageCalculationEvents stateAtCalc attackerId target

        let stateAfterDamage =
            if List.isEmpty damageEvents then stateAtCalc else hooks.FoldEvents stateAtCalc damageEvents

        let destroyed = endStepDestroyed stateAfterDamage attackerId target

        let stateAfter =
            hooks.FoldEvents stateAfterDamage [ EnterAfterDamageCalculation (ctx, flipped, destroyed) ]

        runBds2 hooks stateAfter attackerId target flipped destroyed

    let tryResumeBattleDamage (hooks: Hooks) (state: GameState) : GameState =
        match state.PendingResolution, state.Phase with
        | None, BattlePhase (BattleStep.Damage (ctx, DamageTiming.AfterDamageCalculation (_, destroyed))) ->
            finishDamageStep
                hooks
                (restorePlayerTurnAnsweringPlayer state)
                ctx
                destroyed
        | _ -> state
