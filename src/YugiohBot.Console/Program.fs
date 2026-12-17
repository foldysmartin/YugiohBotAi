open System
open Argu
open YugiohBot.Cards
open YugiohBot.Console
open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.GameLoop
open YugiohBot.RandomPlayer

/// Process exit codes of the console shell.
module ExitCode =
    let [<Literal>] Success = 0
    let [<Literal>] UsageError = 1
    let [<Literal>] SetupFailure = 2

/// Seed used by `demo` when `--seed` is not given.
let [<Literal>] defaultDemoSeed = 42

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
            | Seed _ -> $"RNG seed for the scenario (default {defaultDemoSeed})."

/// Top-level subcommands; with none given the shell runs `duel`.
type CliArgs =
    | [<CliPrefix(CliPrefix.None)>] Duel
    | [<CliPrefix(CliPrefix.None)>] Demo of ParseResults<DemoArgs>
    | [<CliPrefix(CliPrefix.None)>] Help

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Duel -> "Play a duel against a random opponent (default)."
            | Demo _ -> "Run a practice scenario: demo <normal-spell|field-spell|equip-spell|moth|trap> [--seed N]."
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

let private demoRunners : (Quotations.Expr<DemoArgs> * (ConsoleIO -> int -> int)) list =
    [ <@ Normal_Spell @>, NormalSpellDemo.run
      <@ Field_Spell @>, FieldSpellDemo.run
      <@ Equip_Spell @>, EquipSpellDemo.run
      <@ Moth @>, MothEvolutionDemo.run
      <@ Trap @>, TrapDemo.run ]

let private runDemo (io: ConsoleIO) (demo: ParseResults<DemoArgs>) : int =
    let seed = demo.GetResult (Seed, defaultValue = defaultDemoSeed)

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
    | None when args.Contains Help -> runHelp ()
    | None -> runStandardDuel io

[<EntryPoint>]
let main argv =
    try
        dispatch productionIo (parser.ParseCommandLine (argv, raiseOnUsage = true))
    with :? ArguParseException as error ->
        eprintfn "%s" error.Message
        ExitCode.UsageError
