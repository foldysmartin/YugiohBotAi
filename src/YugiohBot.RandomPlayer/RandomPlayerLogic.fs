namespace YugiohBot.RandomPlayer

open YugiohBot.Board

open YugiohBot.Duel
open YugiohBot.GameLoop

module internal RandomPlayerLogic =

    let create (rng: System.Random) (onAction: ActionLogger option) : Player =
        fun state legal ->
            let index = rng.Next legal.Length
            let action = legal.[index]

            match onAction with
            | Some logger -> logger state action
            | None -> ()

            action
