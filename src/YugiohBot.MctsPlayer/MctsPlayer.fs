namespace YugiohBot.MctsPlayer

open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.PlayerView
open YugiohBot.ValueObjects

module MctsPlayer =
    let evaluate (viewer: PlayerId) (observation: PlayerState) : Reward =
        MctsPlayerInternal.evaluate viewer observation

    let private positive (count: int) : Positive<int> =
        match Positive.tryCreate count with
        | Ok value -> value
        | Error error -> invalidOp $"Default search budget {count} is not positive: {error}"

    let defaultConfig: SimulationConfig =
        { IterationsPerDecision = positive 1000
          WorldsPerDecision = positive 4
          Seed = 42 }

    let createAgent (config: SimulationConfig) : Agent =
        fun handle _ legal -> MctsSearch.decide config handle legal

    let private seatOf (setup: MatchSetup) (player: PlayerId) = PlayerPair.get player setup.Seats

    let private playDecisions (setup: MatchSetup) (initial: DuelState) : MatchResult =
        let rec loop (state: DuelState) (decisionIndex: int) =
            match state.Board.GameOver with
            | Some(winner, reason) ->
                { FinalState = state
                  Winner = winner
                  Reason = reason }
            | None ->
                let legal = Duel.actions state
                let seat = Duel.answeringPlayer state
                let handle = Handle.create state seat decisionIndex
                let action = (seatOf setup seat).Agent handle (PlayerView.project seat state) legal

                if not (List.contains action legal) then
                    invalidOp $"Agent for {seat} returned illegal action {action}; legal actions: {legal}"

                match Duel.apply state action with
                | Ok next -> loop next (decisionIndex + 1)
                | Error error -> invalidOp $"Applying legal action {action} failed: {error}"

        loop initial 0

    let runMatch (setup: MatchSetup) : Result<MatchResult, SetupError> =
        Duel.createGame
            (System.Random setup.Seed)
            setup.FirstPlayer
            (seatOf setup Player1).Deck
            (seatOf setup Player2).Deck
        |> Result.map (playDecisions setup)
