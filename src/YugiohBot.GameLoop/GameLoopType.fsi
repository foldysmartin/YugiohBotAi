namespace YugiohBot.GameLoop

open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.PlayerView

/// <summary>Strategy that chooses one action for the answering player from their redacted view.</summary>
/// <remarks>
/// Receives the <see cref="T:YugiohBot.PlayerView.PlayerState"/> projected for the answering player and
/// the list of legal <see cref="T:YugiohBot.Duel.Action"/> values. The returned action must be one of
/// the legal actions supplied.
/// </remarks>
/// <seealso cref="T:YugiohBot.PlayerView.PlayerState"/>
/// <seealso cref="T:YugiohBot.Duel.Action"/>
type Player = PlayerState -> Action list -> Action
