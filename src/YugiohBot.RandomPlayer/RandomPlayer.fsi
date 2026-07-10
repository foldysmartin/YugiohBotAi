namespace YugiohBot.RandomPlayer

open YugiohBot.GameLoop

module RandomPlayer =
    /// <summary>Creates a random player that picks uniformly from legal actions.</summary>
    /// <param name="rng">Random source for action selection.</param>
    /// <returns>A <see cref="T:YugiohBot.GameLoop.Player"/> strategy.</returns>
    /// <remarks>Delegates to internal random player logic.</remarks>
    /// <seealso cref="M:YugiohBot.RandomPlayer.RandomPlayer.createWithLogger(System.Random,YugiohBot.RandomPlayer.ActionLogger)"/>
    val create: System.Random -> Player

    /// <summary>Creates a random player that logs each chosen action.</summary>
    /// <param name="rng">Random source for action selection.</param>
    /// <param name="onAction">Callback invoked after each random choice.</param>
    /// <returns>A <see cref="T:YugiohBot.GameLoop.Player"/> strategy.</returns>
    /// <remarks>Delegates to internal random player logic.</remarks>
    /// <seealso cref="T:YugiohBot.RandomPlayer.ActionLogger"/>
    val createWithLogger: System.Random -> ActionLogger -> Player
