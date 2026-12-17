namespace YugiohBot.MctsPlayer

open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.PlayerView
open YugiohBot.ValueObjects

/// <summary>Search budget and seed for a searching agent.</summary>
type SimulationConfig = {
    /// <summary>Playouts per sampled world, per decision.</summary>
    IterationsPerDecision: Positive<int>
    /// <summary>Sampled worlds per decision; total playouts are iterations times worlds.</summary>
    WorldsPerDecision: Positive<int>
    /// <summary>Base seed; per-decision and per-world random streams are derived from it.</summary>
    Seed: int
}

/// <summary>Per-decision access to the true duel state for a searching agent.</summary>
/// <remarks>Created only by the match harness; its contents cannot be read outside this assembly.
/// Valid for the one decision it was created for.</remarks>
[<Sealed>]
type Handle

/// <summary>Operations on <see cref="T:YugiohBot.MctsPlayer.Handle"/>.</summary>
module Handle =
    /// <summary>Creates the handle for one decision.</summary>
    val internal create: state: DuelState -> seat: PlayerId -> decisionIndex: int -> Handle
    /// <summary>The true duel state at the decision.</summary>
    val internal state: handle: Handle -> DuelState
    /// <summary>The player answering the decision.</summary>
    val internal seat: handle: Handle -> PlayerId
    /// <summary>The zero-based index of the decision within its match.</summary>
    val internal decisionIndex: handle: Handle -> int

/// <summary>A searching player: given the true-state handle, its observation and the legal actions, picks one.</summary>
type Agent = Handle -> PlayerState -> Action list -> Action

/// <summary>One player's deck and agent in a match.</summary>
[<NoEquality; NoComparison>]
type Seat = {
    /// <summary>The cards the player's deck is built from.</summary>
    Deck: Card list
    /// <summary>The agent that answers this player's decisions.</summary>
    Agent: Agent
}

/// <summary>Everything needed to play one match.</summary>
[<NoEquality; NoComparison>]
type MatchSetup = {
    /// <summary>Seed for deck shuffling.</summary>
    Seed: int
    /// <summary>The player who takes the first turn.</summary>
    FirstPlayer: PlayerId
    /// <summary>Both players' seats.</summary>
    Seats: PlayerPair<Seat>
}

/// <summary>The outcome of a finished match.</summary>
[<NoEquality; NoComparison>]
type MatchResult = {
    /// <summary>The duel state when the match ended.</summary>
    FinalState: DuelState
    /// <summary>The winning player.</summary>
    Winner: PlayerId
    /// <summary>Why the match ended.</summary>
    Reason: GameEndReason
}
