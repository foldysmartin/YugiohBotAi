namespace YugiohBot.GameLoop

open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.PlayerView

type Player = PlayerState -> Action list -> Action
