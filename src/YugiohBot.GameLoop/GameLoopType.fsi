namespace YugiohBot.GameLoop

open YugiohBot.Board

open YugiohBot.Duel
/// <summary>Strategy function that chooses one legal action for the active player.</summary>
/// <remarks>
/// Receives the current <see cref="T:YugiohBot.Duel.GameState"/> and the list of legal
/// <see cref="T:YugiohBot.Duel.GameAction"/> values, and returns the chosen action.
/// </remarks>
/// <seealso cref="T:YugiohBot.Duel.GameState"/>
/// <seealso cref="T:YugiohBot.Duel.GameAction"/>
type Player = GameState -> GameAction list -> GameAction
