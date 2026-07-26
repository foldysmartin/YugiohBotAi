namespace YugiohBot.GameLoop

open YugiohBot.Board

open YugiohBot.Duel
module internal GameLoopLogic =

    let rec pickLegalAction (player: Player) (state: GameState) (legal: GameAction list) : GameAction =
        let action = player state legal

        if List.contains action legal then
            action
        else
            pickLegalAction player state legal

    let runDuel (resolvePlayer: PlayerId -> Player) (initialState: GameState) : GameState * PlayerId * GameEndReason =
        let rec loop (state: GameState) : GameState =
            match state.GameOver with
            | Some _ -> state
            | None ->
                let legal = Duel.actions state
                let player = resolvePlayer state.ActivePlayer
                let action = pickLegalAction player state legal
                let newState =
                    match Duel.apply state action with
                    | Ok state -> state
                    | Error error -> failwith $"apply failed after legal action validation: {error}"
                loop newState

        let finalState = loop initialState

        match finalState.GameOver with
        | Some (winner, reason) -> (finalState, winner, reason)
        | None -> failwith "runDuel finished without GameOver"
