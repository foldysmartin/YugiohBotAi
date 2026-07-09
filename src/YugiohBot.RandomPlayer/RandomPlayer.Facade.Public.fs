namespace YugiohBot.RandomPlayer

open YugiohBot.GameLoop

module RandomPlayer =
    let create (rng: System.Random) : Player =
        RandomPlayerLogic.create rng None

    let createWithLogger (rng: System.Random) (onAction: ActionLogger) : Player =
        RandomPlayerLogic.create rng (Some onAction)
