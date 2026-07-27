namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>Helpers for projecting and updating <see cref="T:YugiohBot.Duel.DuelState"/> through <see cref="T:YugiohBot.Duel.GameState"/> views.</summary>
module internal DuelStateAccess =

    let answeringPlayer (state: DuelState) = state.AnsweringPlayer

    let zones (state: DuelState) = state.Zones

    let pendingResolution (state: DuelState) = state.PendingResolution

    let chain (state: DuelState) = state.Chain

    let board (state: DuelState) = state.Board

    let gameOver (state: DuelState) = state.Board.GameOver

    let phase (state: DuelState) = state.Board.Phase

    let turnNumber (state: DuelState) = state.Board.TurnNumber

    let playerTurn (state: DuelState) = state.Board.PlayerTurn

    let lifePoints (state: DuelState) = state.Board.LifePoints

    let additionalVisibility (state: DuelState) = state.AdditionalVisibility

    let eventHistory (state: DuelState) = state.EventHistory

    let createInitial
        (board: Board.BoardState)
        (zones: Map<PlayerId, PlayerZones>)
        (answeringPlayer: PlayerId)
        (eventHistory: Events)
        : DuelState =
        {
            Board = board
            EventHistory = eventHistory
            AnsweringPlayer = answeringPlayer
            PendingResolution = None
            Chain = Chain.Empty
            Zones = zones
            AdditionalVisibility = []
        }

    let toGameState (state: DuelState) : GameState =
        {
            PlayerTurn = state.Board.PlayerTurn
            AnsweringPlayer = state.AnsweringPlayer
            TurnNumber = state.Board.TurnNumber
            Phase = state.Board.Phase
            Zones = state.Zones
            LifePoints = state.Board.LifePoints
            GameOver = state.Board.GameOver
            PendingResolution = state.PendingResolution
            Chain = state.Chain
            AdditionalVisibility = state.AdditionalVisibility
        }

    let fromGameStateFields
        (board: Board.BoardState)
        (eventHistory: Events)
        (answeringPlayer: PlayerId)
        (pendingResolution: PendingResolution option)
        (chain: Chain)
        (zones: Map<PlayerId, PlayerZones>)
        (additionalVisibility: AdditionalVisibility list)
        : DuelState =
        {
            Board = board
            EventHistory = eventHistory
            AnsweringPlayer = answeringPlayer
            PendingResolution = pendingResolution
            Chain = chain
            Zones = zones
            AdditionalVisibility = additionalVisibility
        }

    let withGameState (state: DuelState) (update: GameState -> GameState) : DuelState =
        let updated = update (toGameState state)
        let board = CardDataProjection.ofGameStateBoardFields updated

        fromGameStateFields
            board
            state.EventHistory
            updated.AnsweringPlayer
            updated.PendingResolution
            updated.Chain
            updated.Zones
            updated.AdditionalVisibility

    let appendEventHistory (state: DuelState) (events: Events) : DuelState =
        if List.isEmpty events then
            state
        else
            { state with EventHistory = state.EventHistory @ events }

    let applyBoardEvents (state: DuelState) (events: Events) : DuelState =
        let afterBoard =
            CardDataProjection.applyBoardEvents (toGameState state) events

        appendEventHistory (withGameState state (fun _ -> afterBoard)) events
