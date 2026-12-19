namespace YugiohBot.MctsPlayer

open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.PlayerView
open YugiohBot.ValueObjects

/// <summary>Search budget and seed for a searching agent.</summary>
type SimulationConfig = {
    /// <summary>Playouts per sampled world, per decision.</summary>
    IterationsPerDecision: Positive<int>
    /// <summary>Sampled worlds per decision; total playouts are iterations times worlds.</summary>
    WorldsPerDecision: Positive<int>
    /// <summary>Base seed; per-decision and per-world random streams are derived from it.</summary>
    Seed: int
}
