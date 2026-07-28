namespace YugiohBot.Tests.StepDefinitions

open TickSpec
open global.Xunit
open YugiohBot.Cards
open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.GameLoop
open YugiohBot.RandomPlayer
open StepHelpers

type GameLoopSteps() =
    let mutable player1Deck: Card list = []
    let mutable player2Deck: Card list = []
    let mutable gameState: DuelState option = None
    let mutable seededRng: System.Random option = None
    let mutable loggedActionCount = 0

    let requireState () =
        match gameState with
        | Some state -> state
        | None -> failwith "No game state in game loop context"

    let stubPlayer (_state: DuelState) (legal: Action list) : Action =
        legal.Head

    let retryingStubPlayer =
        let attempts = ref 0

        fun (_state: DuelState) (legal: Action list) ->
            attempts := !attempts + 1

            if !attempts = 1 then
                EnterBattlePhase
            else
                legal.Head

    [<Given>]
    member _.``player (.*) has a deck of (.*) cards for the game loop`` (player, count) =
        let playerId = parsePlayer player

        let otherDeck =
            match playerId with
            | Player1 -> player2Deck
            | Player2 -> player1Deck

        // Full reset for isolation, then restore the other player's already-built deck bag.
        resetCardRegistry ()
        otherDeck |> List.iter rememberCard

        let prefix =
            match playerId with
            | Player1 -> "P1LoopCard"
            | Player2 -> "P2LoopCard"

        let deck = makeDeck prefix (int count)

        match playerId with
        | Player1 -> player1Deck <- deck
        | Player2 -> player2Deck <- deck

    [<Given>]
    member _.``two random decks built from the card pool with seed (.*)`` (seed) =
        resetCardRegistry ()
        let rng, deck1, deck2 = buildSeededRandomDecks (int seed)
        seededRng <- Some rng
        player1Deck <- deck1
        player2Deck <- deck2

    [<Given>]
    member _.``a game started with a random first player with seed (.*)`` (_seed) =
        let rng =
            match seededRng with
            | Some r -> r
            | None -> failwith "Seeded RNG not initialized; build random decks first"

        let firstPlayer = randomFirstPlayer rng

        match Duel.createGame rng firstPlayer player1Deck player2Deck with
        | Ok state -> gameState <- Some state
        | Error error -> failwith $"createGame failed: {error}"

    [<When>]
    member _.``a game loop duel starts with player (.*) going first`` (player) =
        match Duel.createGame testRng (parsePlayer player) player1Deck player2Deck with
        | Ok state -> gameState <- Some state
        | Error error -> failwith $"createGame failed: {error}"

    [<When>]
    member _.``the duel is run with a stub player that always picks the first legal action`` () =
        let state = requireState ()
        let finalState, _, _ = GameLoop.runDuel (fun _ -> stubPlayer) state
        gameState <- Some finalState

    [<When>]
    member _.``the duel is run with a stub player that returns an illegal action once then the first legal action`` () =
        let state = requireState ()
        let finalState, _, _ = GameLoop.runDuel (fun _ -> retryingStubPlayer) state
        gameState <- Some finalState

    [<When>]
    member _.``the duel is run with a silent random player with seed (.*)`` (seed) =
        let rng = System.Random(int seed)
        let state = requireState ()
        let finalState, _, _ = GameLoop.runDuel (fun _ -> RandomPlayer.create rng) state
        gameState <- Some finalState

    [<When>]
    member _.``the duel is run with a random player with logger and seed (.*)`` (seed) =
        loggedActionCount <- 0
        let rng = System.Random(int seed)
        let state = requireState ()

        let finalState, _, _ =
            GameLoop.runDuel (fun _ ->
                RandomPlayer.createWithLogger rng (fun _ _ -> loggedActionCount <- loggedActionCount + 1))
                state

        gameState <- Some finalState

    [<When>]
    member _.``two random players play the duel to completion with seed (.*)`` (_seed) =
        let rng =
            match seededRng with
            | Some r -> r
            | None -> failwith "Seeded RNG not initialized; build random decks and start game first"

        let state = requireState ()
        let finalState, _, _ = GameLoop.runDuel (resolveRandomPlayers rng) state
        gameState <- Some finalState

    [<Then>]
    member _.``the duel ends with a winner`` () =
        let state = requireState ()
        Assert.True(state.Board.GameOver.IsSome, "Expected GameOver to be Some")

        match state.Board.GameOver with
        | Some (Player1, _) | Some (Player2, _) -> ()
        | None -> failwith "Expected GameOver to be Some"

    [<Then>]
    member _.``at least one action was logged`` () =
        Assert.True(loggedActionCount > 0, "Expected createWithLogger to log at least one action")
