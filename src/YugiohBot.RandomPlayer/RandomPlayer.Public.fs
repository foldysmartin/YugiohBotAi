namespace YugiohBot.RandomPlayer

open YugiohBot.Duel
open YugiohBot.GameLoop

type ActionLogger = GameState -> GameAction -> unit

module internal RandomPlayerLogic =

    let private applicableActions (state: GameState) : GameAction list =
        actions state
        |> List.filter (fun action ->
            match apply state action with
            | Ok _ -> true
            | Error _ -> false)

    let create (rng: System.Random) (onAction: ActionLogger option) : Player =
        fun state ->
            let legal = applicableActions state
            let index = rng.Next legal.Length
            let action = legal.[index]

            match onAction with
            | Some logger -> logger state action
            | None -> ()

            action

module RandomPlayer =
    let create (rng: System.Random) : Player =
        RandomPlayerLogic.create rng None

    let createWithLogger (rng: System.Random) (onAction: ActionLogger) : Player =
        RandomPlayerLogic.create rng (Some onAction)
