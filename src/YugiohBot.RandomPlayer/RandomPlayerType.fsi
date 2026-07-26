namespace YugiohBot.RandomPlayer

open YugiohBot.Board

open YugiohBot.Duel
/// <summary>Callback invoked when a random player chooses an action.</summary>
/// <remarks>Receives the current <see cref="T:YugiohBot.Duel.GameState"/> and chosen <see cref="T:YugiohBot.Duel.GameAction"/>.</remarks>
/// <seealso cref="T:YugiohBot.Duel.GameState"/>
/// <seealso cref="T:YugiohBot.Duel.GameAction"/>
type ActionLogger = GameState -> GameAction -> unit
