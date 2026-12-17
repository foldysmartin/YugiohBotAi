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

    let state handle = handle.State
    let seat handle = handle.Seat
    let decisionIndex handle = handle.DecisionIndex

type Agent = Handle -> PlayerState -> Action list -> Action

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
