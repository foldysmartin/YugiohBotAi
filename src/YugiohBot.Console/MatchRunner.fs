namespace YugiohBot.Console

open YugiohBot.Duel
open YugiohBot.GameLoop

module internal MatchRunner =

    let private applicableActions (state: GameState) : GameAction list =
        actions state
        |> List.filter (fun action ->
            match apply state action with
            | Ok _ -> true
            | Error _ -> false)

    let rec private pickLegalAction (player: Player) (state: GameState) (legal: GameAction list) : GameAction =
        let action = player state

        if List.contains action legal then
            action
        else
            pickLegalAction player state legal

    /// Runs a duel with board refresh hooks for the human seat (spec §6.2).
    let runInteractiveDuel
        (humanPlayer: PlayerId)
        (io: ConsoleIO)
        (resolvePlayer: PlayerId -> Player)
        (initialState: GameState)
        : GameState * PlayerId * GameEndReason =
        let rec loop (state: GameState) : GameState =
            match state.GameOver with
            | Some _ -> state
            | None ->
                let legal = applicableActions state
                let activePlayer = state.ActivePlayer

                if activePlayer = humanPlayer then
                    io.WriteLine (Display.formatBoard humanPlayer state)

                let player = resolvePlayer activePlayer
                let action = pickLegalAction player state legal
                let newState =
                    match apply state action with
                    | Ok state -> state
                    | Error error -> failwith $"apply failed after legal action validation: {error}"

                let stateAfterAction =
                    if activePlayer = humanPlayer then
                        io.WriteLine (Display.formatBoard humanPlayer newState)
                        newState
                    else
                        newState

                loop stateAfterAction

        let finalState = loop initialState

        match finalState.GameOver with
        | Some (winner, reason) -> (finalState, winner, reason)
        | None -> failwith "runDuel finished without GameOver"
