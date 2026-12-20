namespace YugiohBot.MctsPlayer

open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.PlayerView
open YugiohBot.ValueObjects

type SimulationConfig = {
    IterationsPerDecision: Positive<int>
    WorldsPerDecision: Positive<int>
    Seed: int
}
