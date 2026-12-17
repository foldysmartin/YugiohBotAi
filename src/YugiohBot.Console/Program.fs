open System
open YugiohBot.Cards
open YugiohBot.Console
open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.GameLoop
open YugiohBot.RandomPlayer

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
        1
    | Ok p1Deck, Ok p2Deck ->
        let firstPlayer = randomFirstPlayer rng

        match Duel.createGame rng firstPlayer p1Deck p2Deck with
        | Error error ->
            eprintfn "%s" (formatSetupError error)
            1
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
            | Some _ -> 0
            | None -> 1

let private hasFlag (argv: string array) (flag: string) =
    let withDashes = "--" + flag
    argv
    |> Array.exists (fun argument ->
        let normalized = argument.Trim().ToLowerInvariant()
        normalized = flag || normalized = withDashes)

[<EntryPoint>]
let main argv =
    let io = productionIo

    if hasFlag argv "normal-spell-demo" then
        NormalSpellDemo.run io
    elif hasFlag argv "field-spell-demo" then
        FieldSpellDemo.run io
    elif hasFlag argv "equip-spell-demo" then
        EquipSpellDemo.run io
    elif hasFlag argv "moth-demo" then
        MothEvolutionDemo.run io
    elif hasFlag argv "trap-demo" then
        TrapDemo.run io
    else
        runStandardDuel io
