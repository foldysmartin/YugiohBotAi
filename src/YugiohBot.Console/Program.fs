open System
open Argu
open YugiohBot.Cards
open YugiohBot.Console
open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.GameLoop
open YugiohBot.RandomPlayer
open YugiohBot.MctsPlayer
open YugiohBot.ValueObjects

/// Process exit codes of the console shell.
module ExitCode =
    let [<Literal>] Success = 0
    let [<Literal>] UsageError = 1
    let [<Literal>] SetupFailure = 2
    let [<Literal>] GateFailed = 3

/// Seed used by `demo` when `--seed` is not given.
let [<Literal>] defaultDemoSeed = 42

/// Seed used by `mcts-match` and `benchmark` when `--seed` is not given.
let [<Literal>] defaultSearchSeed = 42

/// Search iterations per world when `--iterations` is not given.
let defaultIterations = Positive.value MctsPlayer.defaultConfig.IterationsPerDecision

/// Sampled worlds per decision when `--worlds` is not given.
let defaultWorlds = Positive.value MctsPlayer.defaultConfig.WorldsPerDecision


/// Practice scenarios selectable with the `demo` subcommand.
type DemoArgs =
    | [<CliPrefix(CliPrefix.None)>] Normal_Spell
    | [<CliPrefix(CliPrefix.None)>] Field_Spell
    | [<CliPrefix(CliPrefix.None)>] Equip_Spell
    | [<CliPrefix(CliPrefix.None)>] Moth
    | [<CliPrefix(CliPrefix.None)>] Trap
    | Seed of int

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Normal_Spell -> "Normal Spell practice scenario."
            | Field_Spell -> "Field Spell practice scenario."
            | Equip_Spell -> "Equip Spell practice scenario."
            | Moth -> "Moth evolution practice scenario."
            | Trap -> "Trap practice scenario."
            | DemoArgs.Seed _ -> $"RNG seed for the scenario (default {defaultDemoSeed})."

/// Options of `mcts-match`.
type MatchArgs =
    | Timing
    | Seed of int
    | First_Player of int
    | Iterations of int
    | Worlds of int

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Timing -> "Print decision count and search time to stderr (stdout stays deterministic)."
            | Seed _ -> $"Seed for decks and search (default {defaultSearchSeed})."
            | First_Player _ -> "First player, 1 or 2 (default 1)."
            | Iterations _ -> $"Search iterations per world and decision (default {defaultIterations})."
            | Worlds _ -> $"Sampled worlds per decision (default {defaultWorlds})."

/// Options of `benchmark`; exactly one of `quick` and `full`.
type BenchmarkArgs =
    | [<CliPrefix(CliPrefix.None)>] Quick
    | [<CliPrefix(CliPrefix.None)>] Full
    | Seed of int
    | First_Player of int
    | Iterations of int
    | Worlds of int

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Quick -> "50 duels (25 seat-swapped pairs); reports, never gates."
            | Full -> "1000 duels (500 pairs); exits 3 when the target lower bound is below 0.60."
            | Seed _ -> $"Base seed; pair i uses seed + i (default {defaultSearchSeed})."
            | First_Player _ -> "First player, 1 or 2 (default: random per pair)."
            | Iterations _ -> $"Search iterations per world and decision (default {defaultIterations})."
            | Worlds _ -> $"Sampled worlds per decision (default {defaultWorlds})."

/// Top-level subcommands; with none given the shell runs `duel`.
type CliArgs =
    | [<CliPrefix(CliPrefix.None)>] Duel
    | [<CliPrefix(CliPrefix.None)>] Demo of ParseResults<DemoArgs>
    | [<CliPrefix(CliPrefix.None)>] Mcts_Match of ParseResults<MatchArgs>
    | [<CliPrefix(CliPrefix.None)>] Benchmark of ParseResults<BenchmarkArgs>
    | [<CliPrefix(CliPrefix.None)>] Help

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Duel -> "Play a duel against a random opponent (default)."
            | Demo _ -> "Run a practice scenario: demo <normal-spell|field-spell|equip-spell|moth|trap> [--seed N]."
            | Mcts_Match _ -> "Play one MCTS vs random duel: mcts-match [--seed N] [--first-player 1|2] [--iterations N] [--worlds N]."
            | Benchmark _ -> "Seat-paired MCTS vs random benchmark: benchmark <quick|full> [--seed N] [--first-player 1|2] [--iterations N] [--worlds N]."
            | Help -> "Show this help; exits with code 1."

/// Human is always Player 1; Player 2 is the random AI opponent.
let humanSeat = Player1

let formatDeckError = function
    | DeckError.WrongSize (expected, actual) -> $"Deck must have {expected} cards, got {actual}."
    | DeckError.TooManyCopies (key, count) -> $"Too many copies of \"{key}\": {count} (max 3)."
    | DeckError.EmptyCardPool -> "Card pool is empty; cannot build a deck."

let formatSetupError = function
    | SetupError.DeckTooSmall (player, required, actual) ->
        $"{player} deck too small: need at least {required} cards, got {actual}."
    | SetupError.MissingCardEffects cardId ->
        $"Missing card effects for card {cardId}."

let formatWinner (winner: PlayerId) (reason: GameEndReason) : string =
    let winnerLabel =
        match winner with
        | Player1 -> "Player 1"
        | Player2 -> "Player 2"

    let reasonLabel =
        match reason with
        | GameEndReason.DeckOut loser -> $"{loser} ran out of cards (deck out)."
        | GameEndReason.LifePointsDepleted loser -> $"{loser} Life Points reached 0."

    $"Winner: {winnerLabel}. {reasonLabel}"

let formatHumanResult (winner: PlayerId) (reason: GameEndReason) : string =
    let outcome =
        if winner = humanSeat then "You win!"
        else "You lose!"

    let detail =
        match reason with
        | GameEndReason.DeckOut loser ->
            if loser = humanSeat then "You ran out of cards (deck out)."
            else "Opponent ran out of cards (deck out)."
        | GameEndReason.LifePointsDepleted loser ->
            if loser = humanSeat then "Your Life Points reached 0."
            else "Opponent's Life Points reached 0."

    $"{outcome} {detail}"

let buildDeck (rng: Random) : Result<Card list, DeckError> =
    Cards.buildRandom rng Cards.all

let randomFirstPlayer (rng: Random) : PlayerId =
    if rng.Next 2 = 0 then Player1 else Player2

let productionIo : ConsoleIO =
    { ReadLine = fun () -> Console.ReadLine () |> Option.ofObj |> Option.defaultValue ""
      Write = fun text -> Console.Write text
      WriteLine = fun line -> Console.WriteLine line }

let private runStandardDuel (io: ConsoleIO) =
    let rng = Random ()

    let p1DeckResult = buildDeck rng
    let p2DeckResult = buildDeck rng

    match p1DeckResult, p2DeckResult with
    | Error error, _ | _, Error error ->
        eprintfn "%s" (formatDeckError error)
        ExitCode.SetupFailure
    | Ok p1Deck, Ok p2Deck ->
        let firstPlayer = randomFirstPlayer rng

        match Duel.createGame rng firstPlayer p1Deck p2Deck with
        | Error error ->
            eprintfn "%s" (formatSetupError error)
            ExitCode.SetupFailure
        | Ok initialState ->
            let humanPlayer = ConsolePlayer.create io humanSeat

            let resolvePlayer player =
                if player = humanSeat then
                    humanPlayer
                else
                    let randomPlayer = RandomPlayer.create rng

                    fun state legal ->
                        let action = randomPlayer state legal
                        let labels = ActionLabels.formatActions humanSeat state legal
                        let label = labels.[List.findIndex ((=) action) legal]
                        io.WriteLine $"Opponent: {label}"
                        action

            let finalState, winner, reason =
                GameLoop.runDuel resolvePlayer initialState

            io.WriteLine ""
            io.WriteLine (formatHumanResult winner reason)
            io.WriteLine (formatWinner winner reason)

            match finalState.Board.GameOver with
            | Some _ -> ExitCode.Success
            | None -> ExitCode.UsageError

/// Reads a numeric option that must be at least 1.
let private positiveOption (name: string) (value: int) : Result<Positive<int>, string> =
    Positive.tryCreate value
    |> Result.mapError (fun _ -> $"--{name} must be at least 1, got {value}.")

let private parseFirstPlayer (value: int) : Result<PlayerId, string> =
    match value with
    | 1 -> Ok Player1
    | 2 -> Ok Player2
    | other -> Error $"--first-player must be 1 or 2, got {other}."

let private tryConfig (seed: int) (iterations: int) (worlds: int) : Result<SimulationConfig, string> =
    positiveOption "iterations" iterations
    |> Result.bind (fun iterationCount ->
        positiveOption "worlds" worlds
        |> Result.map (fun worldCount ->
            { IterationsPerDecision = iterationCount
              WorldsPerDecision = worldCount
              Seed = seed }))

let private formatSetupFailure = function
    | DeckFailure error -> formatDeckError error
    | DuelFailure error -> formatSetupError error

let private budgetLabel (config: SimulationConfig) =
    $"{Positive.value config.IterationsPerDecision}×{Positive.value config.WorldsPerDecision}"

let private playerLabel (player: PlayerId) =
    match player with
    | Player1 -> "Player1"
    | Player2 -> "Player2"

let private usageError (message: string) : int =
    eprintfn "%s" message
    ExitCode.UsageError

/// Wraps an agent so each decision's duration in milliseconds is appended to `timings`.
let private timed (timings: ResizeArray<float>) (agent: Agent) : Agent =
    fun handle observation legal ->
        let clock = Diagnostics.Stopwatch.StartNew ()
        let action = agent handle observation legal
        timings.Add clock.Elapsed.TotalMilliseconds
        action

let private reportTiming (timings: ResizeArray<float>) =
    let decisions = timings.Count
    let total = Seq.sum timings
    eprintfn "Timing: %d decisions, %.1f s search, %.1f ms per decision" decisions (total / 1000.0) (total / float (max 1 decisions))

let private playMctsMatch (io: ConsoleIO) (seed: int) (first: PlayerId) (config: SimulationConfig) (timings: ResizeArray<float>) : int =
    let rng = Random seed

    match buildDeck rng, buildDeck rng with
    | Error error, _ | _, Error error ->
        eprintfn "%s" (formatDeckError error)
        ExitCode.SetupFailure
    | Ok mctsDeck, Ok randomDeck ->
        let mcts = timed timings (MctsPlayer.createAgent config)
        let random = BenchmarkMode.asAgent (RandomPlayer.create (Random (seed + 1)))

        let setup : MatchSetup =
            { Seed = seed
              FirstPlayer = first
              Seats =
                { Player1 = { Deck = mctsDeck; Agent = mcts }
                  Player2 = { Deck = randomDeck; Agent = random } } }

        match MctsPlayer.runMatch setup with
        | Error error ->
            eprintfn "%s" (formatSetupError error)
            ExitCode.SetupFailure
        | Ok result ->
            let turn = Positive.value result.FinalState.Board.TurnNumber
            io.WriteLine $"Seed {seed} · first player: {playerLabel first} · MCTS ({budgetLabel config}) vs Random"
            io.WriteLine $"Winner: {playerLabel result.Winner} ({result.Reason}) after {turn} turns"
            ExitCode.Success

let private runMctsMatch (io: ConsoleIO) (args: ParseResults<MatchArgs>) : int =
    let seed = args.GetResult (MatchArgs.Seed, defaultValue = defaultSearchSeed)
    let timings = ResizeArray<float> ()

    let setup =
        parseFirstPlayer (args.GetResult (MatchArgs.First_Player, defaultValue = 1))
        |> Result.bind (fun first ->
            tryConfig
                seed
                (args.GetResult (MatchArgs.Iterations, defaultValue = defaultIterations))
                (args.GetResult (MatchArgs.Worlds, defaultValue = defaultWorlds))
            |> Result.map (fun config -> first, config))

    match setup with
    | Error message -> usageError message
    | Ok (first, config) ->
        let exitCode = playMctsMatch io seed first config timings
        if args.Contains MatchArgs.Timing then reportTiming timings
        exitCode

let private runBenchmark (io: ConsoleIO) (args: ParseResults<BenchmarkArgs>) : int =
    let seed = args.GetResult (BenchmarkArgs.Seed, defaultValue = defaultSearchSeed)

    let kind =
        match args.Contains BenchmarkArgs.Quick, args.Contains BenchmarkArgs.Full with
        | true, false -> Ok BenchmarkKind.Quick
        | false, true -> Ok BenchmarkKind.Full
        | _ -> Error "benchmark needs exactly one of: quick, full."

    let firstPlayer =
        args.TryGetResult BenchmarkArgs.First_Player
        |> Option.map (parseFirstPlayer >> Result.map Some)
        |> Option.defaultValue (Ok None)

    let config =
        tryConfig
            seed
            (args.GetResult (BenchmarkArgs.Iterations, defaultValue = defaultIterations))
            (args.GetResult (BenchmarkArgs.Worlds, defaultValue = defaultWorlds))

    match kind, firstPlayer, config with
    | Error message, _, _ | _, Error message, _ | _, _, Error message -> usageError message
    | Ok kind, Ok firstPlayer, Ok config ->
        match BenchmarkMode.run io.WriteLine kind seed firstPlayer config with
        | Error failure ->
            eprintfn "%s" (formatSetupFailure failure)
            ExitCode.SetupFailure
        | Ok summary ->
            BenchmarkMode.summaryLines summary |> List.iter io.WriteLine

            if BenchmarkMode.gateFailed summary then ExitCode.GateFailed else ExitCode.Success

let private demoRunners : (Quotations.Expr<DemoArgs> * (ConsoleIO -> int -> int)) list =
    [ <@ Normal_Spell @>, NormalSpellDemo.run
      <@ Field_Spell @>, FieldSpellDemo.run
      <@ Equip_Spell @>, EquipSpellDemo.run
      <@ Moth @>, MothEvolutionDemo.run
      <@ Trap @>, TrapDemo.run ]

let private runDemo (io: ConsoleIO) (demo: ParseResults<DemoArgs>) : int =
    let seed = demo.GetResult (DemoArgs.Seed, defaultValue = defaultDemoSeed)

    match demoRunners |> List.filter (fun (kind, _) -> demo.Contains kind) with
    | [ _, run ] -> run io seed
    | _ ->
        eprintfn "demo needs exactly one of: normal-spell, field-spell, equip-spell, moth, trap."
        ExitCode.UsageError

let private parser =
    ArgumentParser.Create<CliArgs> (programName = "yugiohbot")

let private runHelp () : int =
    printfn "%s" (parser.PrintUsage ())
    ExitCode.UsageError

let private dispatch (io: ConsoleIO) (args: ParseResults<CliArgs>) : int =
    match args.TryGetResult Demo with
    | Some demo -> runDemo io demo
    | None ->
        match args.TryGetResult Mcts_Match, args.TryGetResult Benchmark with
        | Some matchArgs, _ -> runMctsMatch io matchArgs
        | None, Some benchmark -> runBenchmark io benchmark
        | None, None when args.Contains Help -> runHelp ()
        | None, None -> runStandardDuel io

[<EntryPoint>]
let main argv =
    try
        dispatch productionIo (parser.ParseCommandLine (argv, raiseOnUsage = true))
    with :? ArguParseException as error ->
        eprintfn "%s" error.Message
        ExitCode.UsageError
