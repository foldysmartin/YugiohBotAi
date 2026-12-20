namespace YugiohBot.MctsPlayer

open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.PlayerView
open YugiohBot.ValueObjects

/// <summary>Per-decision access to the true duel state for a searching agent.</summary>
/// <remarks>Created only by the match harness; its contents cannot be read outside this assembly.
/// Valid for the one decision it was created for.</remarks>
[<Sealed>]
type Handle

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

/// <summary>Search reward for one player, bounded to [-1, 1].</summary>
/// <remarks>Only <see cref="M:YugiohBot.MctsPlayer.MctsPlayer.evaluate(YugiohBot.Board.PlayerId,YugiohBot.PlayerView.PlayerState)"/> creates one.</remarks>
[<Struct>]
type Reward = private Reward of float

/// <summary>Operations on <see cref="T:YugiohBot.MctsPlayer.Reward"/>.</summary>
module Reward =
    /// <summary>The reward as a float in [-1, 1].</summary>
    val value: reward: Reward -> float

/// <summary>Monte Carlo tree search player over redacted observations.</summary>
module MctsPlayer =
    /// <summary>Bounded score of an observation for <paramref name="viewer"/>.</summary>
    /// <param name="viewer">The player to score for.</param>
    /// <param name="observation">The redacted observation to score.</param>
    /// <returns>1.0 if the viewer has won, -1.0 if lost, otherwise strictly between.</returns>
    /// <remarks>Pure and deterministic; the score weighs life points, face-up attack, hand and graveyard size, and normal summon availability.</remarks>
    val evaluate: viewer: PlayerId -> observation: PlayerState -> Reward

    /// <summary>Default budget: 50 iterations per world, 4 worlds, seed 42.</summary>
    /// <remarks>Chosen from the Phase 1 pilot so that <c>benchmark full</c> fits in about 7 hours; see the README benchmark section.</remarks>
    val defaultConfig: SimulationConfig

    /// <summary>Creates a search agent that samples worlds and runs MCTS in each.</summary>
    /// <param name="config">The per-decision budget and the base seed.</param>
    /// <returns>An agent to seat in <see cref="M:YugiohBot.MctsPlayer.MctsPlayer.runMatch(YugiohBot.MctsPlayer.MatchSetup)"/>.</returns>
    /// <remarks>
    /// Each decision samples <c>WorldsPerDecision</c> worlds from the handle's true state (the opponent's
    /// unseen hand and deck reshuffled together, the agent's own deck reshuffled), runs
    /// <c>IterationsPerDecision</c> UCB1 iterations in each world in parallel, and returns the action with
    /// the most root visits summed across worlds; ties go to the earliest legal action. A world in which
    /// an action fails to apply is discarded; if every world is discarded the first legal action is returned.
    /// A single legal action is returned without search.
    /// Deterministic for a given config, observation, and decision; always returns a legal action.
    /// </remarks>
    val createAgent: config: SimulationConfig -> Agent

    /// <summary>Plays one duel between two seated agents.</summary>
    /// <param name="setup">The seed, first player, and each seat's deck and agent.</param>
    /// <returns><c>Error</c> when the duel cannot be set up from the decks; otherwise the finished match.</returns>
    /// <remarks>Each decision gives the answering agent a fresh <see cref="T:YugiohBot.MctsPlayer.Handle"/> and the
    /// <see cref="M:YugiohBot.PlayerView.PlayerView.project(YugiohBot.Board.PlayerId,YugiohBot.Duel.DuelState)"/> of its seat.
    /// Returns at once, without asking an agent, if the duel is already over.</remarks>
    /// <exception cref="T:System.InvalidOperationException">An agent returned an action outside the legal list (the message names the action and the list), or applying a legal action failed.</exception>
    val runMatch: setup: MatchSetup -> Result<MatchResult, SetupError>
