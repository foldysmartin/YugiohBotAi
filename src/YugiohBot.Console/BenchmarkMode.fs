namespace YugiohBot.Console

open System
open System.Diagnostics
open YugiohBot.Board
open YugiohBot.Cards
open YugiohBot.Duel
open YugiohBot.GameLoop
open YugiohBot.MctsPlayer
open YugiohBot.RandomPlayer
open YugiohBot.ValueObjects

/// How many duels the benchmark plays: `Quick` 25 pairs, `Full` 500 pairs.
type BenchmarkKind =
    | Quick
    | Full

/// Why a benchmark or match could not start.
type SetupFailure =
    | DeckFailure of DeckError
    | DuelFailure of SetupError

/// Outcome of one benchmark phase: how often the first agent won.
type PhaseResult = { Pairs: int; Duels: int; Wins: int }

/// Everything the benchmark reports.
type BenchmarkSummary =
    { Kind: BenchmarkKind
      Seed: int
      Config: SimulationConfig
      Calibration: PhaseResult
      Target: PhaseResult
      WallTime: TimeSpan }

module BenchmarkMode =
    /// One-sided 95% z value, used for the gate.
    let [<Literal>] oneSidedZ = 1.645
    /// Two-sided 95% z value, used for the calibration interval.
    let [<Literal>] twoSidedZ = 1.96
    /// A full benchmark passes when the target lower bound reaches this rate.
    let [<Literal>] gateRate = 0.60
    /// Pairs are reported on stdout every this many pairs.
    let [<Literal>] progressEvery = 10
    let [<Literal>] private quickPairs = 25
    let [<Literal>] private fullPairs = 500

    /// Wraps a plain player as an agent that ignores the true-state handle.
    let asAgent (player: Player) : Agent =
        fun _handle observation legal -> player observation legal

    let pairsOf = function
        | Quick -> quickPairs
        | Full -> fullPairs

    let kindName = function
        | Quick -> "quick"
        | Full -> "full"

    /// Wilson score interval bounds for `wins` of `n` at confidence z; returns (lower, upper).
    let wilsonBounds (z: float) (n: int) (wins: int) : float * float =
        let trials = float n
        let rate = float wins / trials
        let zSquared = z * z
        let centre = rate + zSquared / (2.0 * trials)
        let margin = z * sqrt (rate * (1.0 - rate) / trials + zSquared / (4.0 * trials * trials))
        let denominator = 1.0 + zSquared / trials
        (centre - margin) / denominator, (centre + margin) / denominator

    /// Wilson lower bound for `wins` of `n` at z.
    let wilsonLower (z: float) (n: int) (wins: int) : float = fst (wilsonBounds z n wins)

    let private seatOfWinner (seat: PlayerId) (winner: PlayerId) : int = if seat = winner then 1 else 0

    let private playSeated (pairSeed: int) (first: PlayerId) (deck1: Card list) (deck2: Card list) (seat1: Agent) (seat2: Agent) =
        MctsPlayer.runMatch
            { Seed = pairSeed
              FirstPlayer = first
              Seats =
                { Player1 = { Deck = deck1; Agent = seat1 }
                  Player2 = { Deck = deck2; Agent = seat2 } } }
        |> Result.mapError DuelFailure

    /// Plays one seat-swapped pair; returns how many of the two duels agentX won.
    let private playPair
        (firstPlayer: PlayerId option)
        (agents: int -> Agent * Agent)
        (pairSeed: int)
        : Result<int, SetupFailure> =
        let rng = Random pairSeed
        let buildDeck () = Cards.buildRandom rng Cards.all |> Result.mapError DeckFailure

        buildDeck ()
        |> Result.bind (fun deck1 -> buildDeck () |> Result.map (fun deck2 -> deck1, deck2))
        |> Result.bind (fun (deck1, deck2) ->
            let first =
                firstPlayer
                |> Option.defaultWith (fun () -> if rng.Next 2 = 0 then Player1 else Player2)

            let agentX, agentY = agents pairSeed

            playSeated pairSeed first deck1 deck2 agentX agentY
            |> Result.bind (fun duelA ->
                playSeated pairSeed first deck1 deck2 agentY agentX
                |> Result.map (fun duelB ->
                    seatOfWinner Player1 duelA.Winner + seatOfWinner Player2 duelB.Winner)))

    let private rate (phase: PhaseResult) = float phase.Wins / float phase.Duels

    let private progressLine (label: string) (done': int) (pairs: int) (phase: PhaseResult) =
        $"  {label}: pair {done'}/{pairs} · {phase.Wins}/{phase.Duels} won ({rate phase:P1})"

    let private runPhase
        (report: string -> unit)
        (label: string)
        (pairs: int)
        (baseSeed: int)
        (firstPlayer: PlayerId option)
        (agents: int -> Agent * Agent)
        : Result<PhaseResult, SetupFailure> =
        let step (accumulated: Result<PhaseResult, SetupFailure>) (index: int) =
            accumulated
            |> Result.bind (fun phase ->
                playPair firstPlayer agents (baseSeed + index)
                |> Result.map (fun wins ->
                    let next =
                        { Pairs = phase.Pairs + 1
                          Duels = phase.Duels + 2
                          Wins = phase.Wins + wins }

                    if next.Pairs % progressEvery = 0 || next.Pairs = pairs then
                        report (progressLine label next.Pairs pairs next)

                    next))

        List.fold step (Ok { Pairs = 0; Duels = 0; Wins = 0 }) [ 0 .. pairs - 1 ]

    let private randomAgent (seed: int) : Agent = asAgent (RandomPlayer.create (Random seed))

    let private calibrationAgents (pairSeed: int) = randomAgent (pairSeed * 2), randomAgent (pairSeed * 2 + 1)

    let private targetAgents (config: SimulationConfig) (pairSeed: int) =
        MctsPlayer.createAgent { config with Seed = pairSeed }, randomAgent (pairSeed * 2 + 1)

    /// Runs calibration then target; progress goes through `report`.
    let run
        (report: string -> unit)
        (kind: BenchmarkKind)
        (seed: int)
        (firstPlayer: PlayerId option)
        (config: SimulationConfig)
        : Result<BenchmarkSummary, SetupFailure> =
        let clock = Stopwatch.StartNew ()
        let pairs = pairsOf kind
        report $"Calibration (random vs random), {pairs} pairs"

        runPhase report "calibration" pairs seed firstPlayer calibrationAgents
        |> Result.bind (fun calibration ->
            report $"Target (MCTS vs random), {pairs} pairs"

            runPhase report "target" pairs seed firstPlayer (targetAgents config)
            |> Result.map (fun target ->
                { Kind = kind
                  Seed = seed
                  Config = config
                  Calibration = calibration
                  Target = target
                  WallTime = clock.Elapsed }))

    let targetLowerBound (summary: BenchmarkSummary) : float =
        wilsonLower oneSidedZ summary.Target.Duels summary.Target.Wins

    /// True when a `full` run's target lower bound is below the gate.
    let gateFailed (summary: BenchmarkSummary) : bool =
        summary.Kind = Full && targetLowerBound summary < gateRate

    let private budgetText (config: SimulationConfig) =
        $"{Positive.value config.IterationsPerDecision}x{Positive.value config.WorldsPerDecision}"

    let private verdict (summary: BenchmarkSummary) =
        match summary.Kind with
        | Quick -> "not gated (quick)"
        | Full when gateFailed summary -> $"FAIL (lower bound < {gateRate:F2})"
        | Full -> $"PASS (lower bound >= {gateRate:F2})"

    /// The summary table, one line per row.
    let summaryLines (summary: BenchmarkSummary) : string list =
        let target = summary.Target
        let calibration = summary.Calibration
        let wallTime = summary.WallTime.ToString @"hh\:mm\:ss"
        let calLow, calHigh = wilsonBounds twoSidedZ calibration.Duels calibration.Wins

        [ yield $"Benchmark {kindName summary.Kind}"
          yield $"  Duels:        {target.Duels}"
          yield $"  Pairs:        {target.Pairs}"
          yield $"  Target wins:  {target.Wins}"
          yield $"  Target rate:  {rate target:F4}"
          yield $"  Lower bound:  {targetLowerBound summary:F4} (one-sided 95%% Wilson, z = {oneSidedZ})"
          yield $"  Calibration:  {calibration.Wins}/{calibration.Duels} = {rate calibration:F4}, two-sided 95%% Wilson [{calLow:F4}, {calHigh:F4}]"
          if calLow > 0.5 || calHigh < 0.5 then
              yield "  WARNING: calibration interval excludes 0.5; seats or setup are biased."
          yield $"  Budget:       {budgetText summary.Config} (iterations x worlds)"
          yield $"  Seed:         {summary.Seed}"
          yield $"  Wall time:    {wallTime}"
          yield $"  Verdict:      {verdict summary}" ]
