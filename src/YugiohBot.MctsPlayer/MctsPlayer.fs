namespace YugiohBot.MctsPlayer

open YugiohBot.Board
open YugiohBot.PlayerView

[<Struct>]
type Reward = private Reward of float

module Reward =
    let value (Reward reward) = reward

module MctsPlayer =
    let evaluate (viewer: PlayerId) (observation: PlayerState) : Reward =
        Reward(MctsPlayerInternal.evaluate viewer observation)
