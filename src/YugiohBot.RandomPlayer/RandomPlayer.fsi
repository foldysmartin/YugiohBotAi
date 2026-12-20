namespace YugiohBot.RandomPlayer

open YugiohBot.GameLoop

module RandomPlayer =
    /// <summary>Creates a random player that picks uniformly from legal actions.</summary>
    /// <param name="rng">Random source for action selection.</param>
    /// <returns>A <see cref="T:YugiohBot.GameLoop.Player"/> strategy.</returns>
    /// <remarks>Ignores the observation. Advances <paramref name="rng"/> once per decision.</remarks>
    /// <seealso cref="T:YugiohBot.GameLoop.Player"/>
    val create: System.Random -> Player
