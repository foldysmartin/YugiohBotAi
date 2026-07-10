namespace YugiohBot.GameLoop

open YugiohBot.Duel

module GameLoop =
    /// <summary>Runs a full duel to completion using the supplied player strategies.</summary>
    /// <param name="resolvePlayer">Maps each <see cref="T:YugiohBot.Duel.PlayerId"/> to a <see cref="T:YugiohBot.GameLoop.Player"/> strategy.</param>
    /// <param name="initialState">Starting duel state after setup.</param>
    /// <returns>Final state, winning player, and end reason.</returns>
    /// <remarks>Delegates to internal game loop logic.</remarks>
    /// <seealso cref="T:YugiohBot.GameLoop.Player"/>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Duel.GameEndReason"/>
    val runDuel: (PlayerId -> Player) -> GameState -> GameState * PlayerId * GameEndReason
