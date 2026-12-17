namespace YugiohBot.RandomPlayer

open YugiohBot.GameLoop

module internal RandomPlayerLogic =

    let create (rng: System.Random) : Player =
        fun _observation legal -> legal.[rng.Next legal.Length]
