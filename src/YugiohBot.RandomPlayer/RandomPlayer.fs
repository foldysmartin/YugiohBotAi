namespace YugiohBot.RandomPlayer

open YugiohBot.GameLoop

module RandomPlayer =
    let create rng = RandomPlayerLogic.create rng None
    let createWithLogger rng onAction = RandomPlayerLogic.create rng (Some onAction)
