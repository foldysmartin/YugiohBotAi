namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>Player-visible duel snapshot: mechanical board layout and accumulated events.</summary>
/// <remarks>
/// Orchestration fields (<see cref="P:YugiohBot.Duel.DuelState.AnsweringPlayer"/>,
/// <see cref="P:YugiohBot.Duel.DuelState.PendingResolution"/>, <see cref="P:YugiohBot.Duel.DuelState.Chain"/>,
/// card-bearing <see cref="P:YugiohBot.Duel.DuelState.Zones"/>, and
/// <see cref="P:YugiohBot.Duel.DuelState.AdditionalVisibility"/>) are carried on this record for engine
/// round-trips until card hooks migrate off full <see cref="T:YugiohBot.Duel.GameState"/> views.
/// Prefer <see cref="M:YugiohBot.Duel.Duel.answeringPlayer(YugiohBot.Duel.DuelState)"/> over reading
/// <see cref="P:YugiohBot.Duel.DuelState.AnsweringPlayer"/> directly.
/// </remarks>
/// <seealso cref="M:YugiohBot.Duel.Duel.createGame(System.Random,YugiohBot.Board.PlayerId,YugiohBot.Duel.Card list,YugiohBot.Duel.Card list)"/>
/// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
[<NoEquality; NoComparison>]
type DuelState = {
    /// <summary>Current zones, life points, phase, turn, chain ids, and extra visibility.</summary>
    Board: Board.BoardState
    /// <summary>Events applied to the board since duel start, in order.</summary>
    EventHistory: Events
    /// <summary>Player who may act on chained or pending choices.</summary>
    AnsweringPlayer: PlayerId
    /// <summary>Paused effect resolution awaiting a follow-up action, when any.</summary>
    PendingResolution: PendingResolution option
    /// <summary>Open chain links with resolve bodies; board chain ids mirror <see cref="P:YugiohBot.Duel.DuelState.Chain"/>.</summary>
    Chain: Chain
    /// <summary>Card-bearing zones used while effect hooks still require full bundles.</summary>
    Zones: Map<PlayerId, PlayerZones>
    /// <summary>Extra visibility entries with effect bundles attached.</summary>
    AdditionalVisibility: AdditionalVisibility list
}
