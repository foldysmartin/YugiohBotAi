namespace YugiohBot.GameLoop

open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.PlayerView

module internal GameLoopLogic =

    let private chooseLegalAction (player: Player) (viewer: PlayerId) (state: DuelState) : Action =
        let legal = Duel.actions state
        let action = player (PlayerView.project viewer state) legal

        if List.contains action legal then
            action
        else
            invalidOp $"Player {viewer} returned illegal action {action}; legal: {legal}"

    let runDuel (resolvePlayer: PlayerId -> Player) (initialState: DuelState) : DuelState * PlayerId * GameEndReason =
        let rec loop (state: DuelState) : DuelState =
            match state.Board.GameOver with
            | Some _ -> state
            | None ->
                let viewer = Duel.answeringPlayer state
                let action = chooseLegalAction (resolvePlayer viewer) viewer state

                match Duel.apply state action with
                | Ok next -> loop next
                | Error error -> invalidOp $"Applying legal action {action} failed: {error}"

        let finalState = loop initialState

        match finalState.Board.GameOver with
        | Some (winner, reason) -> (finalState, winner, reason)
        | None -> failwith "runDuel finished without GameOver"
