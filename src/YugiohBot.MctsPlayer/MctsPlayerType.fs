namespace YugiohBot.MctsPlayer

open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.PlayerView
open YugiohBot.ValueObjects

type SimulationConfig = {
    IterationsPerDecision: Positive<int>
    WorldsPerDecision: Positive<int>
    Seed: int
}

type Handle = {
    State: DuelState
    Seat: PlayerId
    DecisionIndex: int
}

module Handle =
    let create state seat decisionIndex =
        { State = state; Seat = seat; DecisionIndex = decisionIndex }

    let state (handle: Handle) = handle.State
    let seat (handle: Handle) = handle.Seat
    let decisionIndex (handle: Handle) = handle.DecisionIndex

type Agent = Handle -> PlayerState -> Action list -> Action

[<Struct>]
type Reward = private Reward of float

module Reward =
    let value (Reward reward) = reward
    let win = Reward 1.0
    let loss = Reward -1.0
    let ofScore (scale: float) (score: float) = Reward(tanh (score / scale))
    let negate (Reward reward) = Reward -reward

[<NoEquality; NoComparison>]
type Seat = { Deck: Card list; Agent: Agent }

[<NoEquality; NoComparison>]
type MatchSetup = {
    Seed: int
    FirstPlayer: PlayerId
    Seats: PlayerPair<Seat>
}

[<NoEquality; NoComparison>]
type MatchResult = {
    FinalState: DuelState
    Winner: PlayerId
    Reason: GameEndReason
}
