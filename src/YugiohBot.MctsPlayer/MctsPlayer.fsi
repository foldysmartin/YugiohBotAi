namespace YugiohBot.MctsPlayer

open YugiohBot.Board
open YugiohBot.PlayerView

/// <summary>Search reward for one player, bounded to [-1, 1].</summary>
/// <remarks>Only <see cref="M:YugiohBot.MctsPlayer.MctsPlayer.evaluate(YugiohBot.Board.PlayerId,YugiohBot.PlayerView.PlayerState)"/> creates one.</remarks>
[<Struct>]
type Reward = private Reward of float

/// <summary>Operations on <see cref="T:YugiohBot.MctsPlayer.Reward"/>.</summary>
module Reward =
    /// <summary>The reward as a float in [-1, 1].</summary>
    val value: reward: Reward -> float

/// <summary>Monte Carlo tree search player over redacted observations.</summary>
module MctsPlayer =
    /// <summary>Bounded score of an observation for <paramref name="viewer"/>.</summary>
    /// <param name="viewer">The player to score for.</param>
    /// <param name="observation">The redacted observation to score.</param>
    /// <returns>1.0 if the viewer has won, -1.0 if lost, otherwise strictly between.</returns>
    /// <remarks>Pure and deterministic; the score weighs life points, face-up attack, hand and graveyard size, and normal summon availability.</remarks>
    val evaluate: viewer: PlayerId -> observation: PlayerState -> Reward
