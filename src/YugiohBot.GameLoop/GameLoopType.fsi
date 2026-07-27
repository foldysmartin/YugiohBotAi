namespace YugiohBot.GameLoop

open YugiohBot.Board

open YugiohBot.Duel
/// <summary>Strategy function that chooses one legal action for the answering player.</summary>
/// <remarks>
/// Receives the current <see cref="T:YugiohBot.Duel.DuelState"/> and the list of legal
/// <see cref="T:YugiohBot.Duel.GameAction"/> values, and returns the chosen action.
/// </remarks>
/// <seealso cref="T:YugiohBot.Duel.DuelState"/>
/// <seealso cref="T:YugiohBot.Duel.GameAction"/>
type Player = DuelState -> GameAction list -> GameAction
