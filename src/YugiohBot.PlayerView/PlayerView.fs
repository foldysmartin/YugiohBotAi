namespace YugiohBot.PlayerView

open YugiohBot.Board
open YugiohBot.Duel

module PlayerView =
    let project (viewer: PlayerId) (state: DuelState) : PlayerState = PlayerViewInternal.project viewer state
