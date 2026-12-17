namespace YugiohBot.MctsPlayer

open YugiohBot.Board
open YugiohBot.PlayerView

/// <summary>Monte Carlo tree search player over redacted observations.</summary>
module MctsPlayer =
    /// <summary>Bounded score of an observation for <paramref name="viewer"/>.</summary>
    /// <param name="viewer">The player to score for.</param>
    /// <param name="observation">The redacted observation to score.</param>
    /// <returns>1.0 if the viewer has won, -1.0 if lost, otherwise strictly between.</returns>
    /// <remarks>Pure and deterministic; the score weighs life points, face-up attack, hand and graveyard size, and normal summon availability.</remarks>
    val evaluate: viewer: PlayerId -> observation: PlayerState -> Reward
