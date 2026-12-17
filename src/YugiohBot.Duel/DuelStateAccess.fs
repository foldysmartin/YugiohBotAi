namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>Helpers for projecting and updating <see cref="T:YugiohBot.Duel.DuelState"/> through <see cref="T:YugiohBot.Duel.GameState"/> views.</summary>
module internal DuelStateAccess =

    let opponent =
        function
        | Player1 -> Player2
        | Player2 -> Player1

    let answeringPlayer (state: DuelState) = state.AnsweringPlayer

    let pendingResolution (state: DuelState) = state.PendingResolution

    let chain (state: DuelState) = state.Chain

    let board (state: DuelState) = state.Board

    let effects (state: DuelState) = state.Effects

    let gameOver (state: DuelState) = state.Board.GameOver

    let phase (state: DuelState) = state.Board.Phase

    let turnNumber (state: DuelState) = state.Board.TurnNumber

    let playerTurn (state: DuelState) = state.Board.PlayerTurn

    let lifePoints (state: DuelState) = state.Board.LifePoints

    let additionalVisibility (state: DuelState) = state.Board.AdditionalVisibility

    let eventHistory (state: DuelState) = List.rev state.RecentEvents

    let zones (state: DuelState) = state.Board.Zones

    let createInitial
        (board: Board.BoardState)
        (effects: Map<CardId, CardEffects>)
        (answeringPlayer: PlayerId)
        (recentEvents: Events)
        : DuelState =
        {
            Board = board
            RecentEvents = recentEvents
            AnsweringPlayer = answeringPlayer
            PendingResolution = None
            Chain = Chain.Empty
            Effects = effects
        }

    let toGameState (state: DuelState) : GameState =
        {
            PlayerTurn = state.Board.PlayerTurn
            AnsweringPlayer = state.AnsweringPlayer
            TurnNumber = state.Board.TurnNumber
            Phase = state.Board.Phase
            Zones = state.Board.Zones
            LifePoints = state.Board.LifePoints
            GameOver = state.Board.GameOver
            PendingResolution = state.PendingResolution
            Chain = state.Chain
            AdditionalVisibility = state.Board.AdditionalVisibility
            Effects = state.Effects
        }

    let fromGameStateFields
        (board: Board.BoardState)
        (recentEvents: Events)
        (answeringPlayer: PlayerId)
        (pendingResolution: PendingResolution option)
        (chain: Chain)
        (effects: Map<CardId, CardEffects>)
        : DuelState =
        {
            Board = board
            RecentEvents = recentEvents
            AnsweringPlayer = answeringPlayer
            PendingResolution = pendingResolution
            Chain = chain
            Effects = effects
        }

    let withGameState (state: DuelState) (update: GameState -> GameState) : DuelState =
        let updated = update (toGameState state)
        let board = CardDataProjection.ofGameStateBoardFields updated

        fromGameStateFields
            board
            state.RecentEvents
            updated.AnsweringPlayer
            updated.PendingResolution
            updated.Chain
            updated.Effects

    let appendEventHistory (state: DuelState) (events: Events) : DuelState =
        if List.isEmpty events then
            state
        else
            { state with RecentEvents = List.rev events @ state.RecentEvents }

    let applyBoardEvents (state: DuelState) (events: Events) : Result<DuelState, DuelError> =
        let before = state.Board

        CardDataProjection.applyBoardEvents (toGameState state) events
        |> Result.mapError BoardApply
        |> Result.map (fun afterBoard ->
            let after = withGameState state (fun _ -> afterBoard)

            if after.Board = before then
                after
            else
                appendEventHistory after events)

    let tryGetCard (state: DuelState) (data: CardData) : Card option =
        CardDataProjection.tryGetCard state.Effects data

    let requireCard (state: DuelState) (data: CardData) : Card =
        CardDataProjection.requireCard state.Effects data

    let tryGetEffects (state: DuelState) (cardId: CardId) : CardEffects option =
        Map.tryFind cardId state.Effects

    let boardOfGameState (state: GameState) : Board.BoardState =
        CardDataProjection.ofGameStateBoardFields state
