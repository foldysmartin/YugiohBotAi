namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>Player-visible duel snapshot: mechanical board layout and accumulated events.</summary>
/// <remarks>
/// Orchestration fields (<see cref="P:YugiohBot.Duel.DuelState.AnsweringPlayer"/>,
/// <see cref="P:YugiohBot.Duel.DuelState.PendingResolution"/>, <see cref="P:YugiohBot.Duel.DuelState.Chain"/>,
/// and <see cref="P:YugiohBot.Duel.DuelState.Effects"/>) are carried on this record for engine
/// round-trips. Prefer <see cref="M:YugiohBot.Duel.Duel.answeringPlayer(YugiohBot.Duel.DuelState)"/> over reading
/// <see cref="P:YugiohBot.Duel.DuelState.AnsweringPlayer"/> directly, and
/// <see cref="M:YugiohBot.Duel.Duel.eventHistory(YugiohBot.Duel.DuelState)"/> over reading
/// <see cref="P:YugiohBot.Duel.DuelState.RecentEvents"/> directly. Zones live only on
/// <see cref="P:YugiohBot.Duel.DuelState.Board"/>.
/// </remarks>
/// <seealso cref="M:YugiohBot.Duel.Duel.createGame(System.Random,YugiohBot.Board.PlayerId,YugiohBot.Duel.Card list,YugiohBot.Duel.Card list)"/>
/// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
[<NoEquality; NoComparison>]
type DuelState = {
    /// <summary>Current zones, life points, phase, turn, chain ids, and extra visibility.</summary>
    Board: Board.BoardState
    /// <summary>Board-changing events since duel start, newest first.</summary>
    /// <remarks>
    /// Stored newest first so the engine records each event without copying the history; read it
    /// oldest first with <see cref="M:YugiohBot.Duel.Duel.eventHistory(YugiohBot.Duel.DuelState)"/>.
    /// Only events that change the mechanical <see cref="P:YugiohBot.Duel.DuelState.Board"/>
    /// (including chain-id-only changes) are recorded. Failed or no-op board applies are omitted.
    /// </remarks>
    RecentEvents: Events
    /// <summary>Player who may act on chained or pending choices.</summary>
    AnsweringPlayer: PlayerId
    /// <summary>Paused effect resolution awaiting a follow-up action, when any.</summary>
    PendingResolution: PendingResolution option
    /// <summary>
    /// Open chain links with resolve bodies.
    /// After a successful board apply, <see cref="P:YugiohBot.Duel.Chain.CardIds"/> equals
    /// <see cref="P:YugiohBot.Board.Board.BoardState.Chain"/>.
    /// </summary>
    Chain: Chain
    /// <summary>Effect hooks keyed by card id for every card instance known to the duel.</summary>
    /// <seealso cref="T:YugiohBot.Duel.CardEffects"/>
    Effects: Map<CardId, CardEffects>
}
