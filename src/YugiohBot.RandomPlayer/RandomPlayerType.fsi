namespace YugiohBot.RandomPlayer

open YugiohBot.Board

open YugiohBot.Duel
/// <summary>Callback invoked when a random player chooses an action.</summary>
/// <remarks>Receives the current <see cref="T:YugiohBot.Duel.DuelState"/> and chosen <see cref="T:YugiohBot.Duel.GameAction"/>.</remarks>
/// <seealso cref="T:YugiohBot.Duel.DuelState"/>
/// <seealso cref="T:YugiohBot.Duel.GameAction"/>
type ActionLogger = DuelState -> GameAction -> unit
