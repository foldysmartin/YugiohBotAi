namespace YugiohBot.Shuffle

module Shuffle =
    let shuffle rng items = ShuffleImpl.fisherYatesShuffle rng items
