namespace YugiohBot.Tests.StepDefinitions

open TickSpec
open global.Xunit
open YugiohBot.Duel
open StepHelpers

type GameSteps() =
    let mutable player1Deck: Card list = []
    let mutable player2Deck: Card list = []
    let mutable state: GameState option = None
    let mutable setupError: SetupError option = None
    let mutable applyError: GameError option = None

    let requireState () =
        match state with
        | Some s -> s
        | None -> failwith "No game state in context"

    [<Given>]
    member _.``player (.*) has a deck of (.*) cards`` (player, count) =
        let deck = makeDeck "Card" (int count)

        match parsePlayer player with
        | Player1 -> player1Deck <- deck
        | Player2 -> player2Deck <- deck

    [<When>]
    member _.``a game is created with player (.*) going first`` (player) =
        match createGame (parsePlayer player) player1Deck player2Deck with
        | Ok gameState ->
            state <- Some gameState
            setupError <- None
        | Error e ->
            state <- None
            setupError <- Some e

    [<Given>]
    member _.``player (.*) is in Draw Phase with (.*) cards in deck and (.*) cards in hand`` (player, deckCards, handCards) =
        state <- Some (buildDrawPhaseState (parsePlayer player) (int deckCards) (int handCards))

    [<Given>]
    member _.``the game is in Standby Phase`` () =
        state <- Some (buildStandbyGameState ())
        applyError <- None

    [<Given>]
    member _.``the game ended with player (.*) winning`` (player) =
        state <- Some (buildGameOverState (parsePlayer player))

    [<When>]
    member _.``player (.*) draws`` (player) =
        let current = requireState ()
        let pid = parsePlayerOrRole player current
        Assert.Equal(pid, current.ActivePlayer)

        match apply current Draw with
        | Ok next -> state <- Some next
        | Error e -> failwith $"Expected Ok from Draw, got Error {e}"

    [<When>]
    member _.``the active player ends the phase`` () =
        match apply (requireState ()) EndPhase with
        | Ok next -> state <- Some next
        | Error e -> failwith $"Expected Ok from EndPhase, got Error {e}"

    [<When>]
    member _.``the active player attempts to draw`` () =
        match apply (requireState ()) Draw with
        | Ok _ -> failwith "Expected Error from Draw, got Ok"
        | Error e -> applyError <- Some e

    [<When>]
    member _.``the active player attempts to end the phase`` () =
        match apply (requireState ()) EndPhase with
        | Ok _ -> failwith "Expected Error from EndPhase, got Ok"
        | Error e -> applyError <- Some e

    [<Then>]
    member _.``player (.*) has (.*) cards in deck`` (player, count) =
        Assert.Equal(int count, deckCount (requireState ()) (parsePlayer player))

    [<Then>]
    member _.``player (.*) has (.*) cards in hand`` (player, count) =
        Assert.Equal(int count, handCount (requireState ()) (parsePlayer player))

    [<Then>]
    member _.``the game creation fails with DeckTooSmall`` () =
        match setupError with
        | Some (DeckTooSmall (_, 5, _)) -> ()
        | _ -> failwith $"Expected DeckTooSmall (_, 5, _), got {setupError}"

    [<Then>]
    member _.``the active player is player (.*)`` (player) =
        Assert.Equal(parsePlayer player, (requireState ()).ActivePlayer)

    [<Then>]
    member _.``the phase is Standby Phase`` () =
        Assert.Equal(StandbyPhase, (requireState ()).Phase)

    [<Then>]
    member _.``the phase is Main Phase`` () =
        Assert.Equal(MainPhase, (requireState ()).Phase)

    [<Then>]
    member _.``the phase is still Draw Phase`` () =
        Assert.Equal(DrawPhase, (requireState ()).Phase)

    [<Then>]
    member _.``turn number is (.*)`` (turnNumber) =
        Assert.Equal(int turnNumber, (requireState ()).TurnNumber)

    [<Then>]
    member _.``available actions include EndPhase`` () =
        Assert.Contains(EndPhase, actions (requireState ()))

    [<Then>]
    member _.``no actions are available`` () =
        Assert.Empty(actions (requireState ()))

    [<Then>]
    member _.``the action fails with ActionNotAvailable Draw`` () =
        match applyError with
        | Some (ActionNotAvailable Draw) -> ()
        | _ -> failwith $"Expected ActionNotAvailable Draw, got {applyError}"

    [<Then>]
    member _.``the action fails with ActionNotAvailable EndPhase`` () =
        match applyError with
        | Some (ActionNotAvailable EndPhase) -> ()
        | _ -> failwith $"Expected ActionNotAvailable EndPhase, got {applyError}"

    [<Then>]
    member _.``the game is over`` () =
        Assert.True((requireState ()).GameOver.IsSome)

    [<Then>]
    member _.``player (.*) wins by deck-out`` (player) =
        let winner = parsePlayer player
        let loser = opponentOf winner

        match (requireState ()).GameOver with
        | Some (w, DeckOut l) when w = winner && l = loser -> ()
        | other -> failwith $"Expected Some ({winner}, DeckOut {loser}), got {other}"

    [<Then>]
    member _.``attempting to draw fails with GameIsOver`` () =
        match apply (requireState ()) Draw with
        | Ok _ -> failwith "Expected Error GameIsOver"
        | Error GameIsOver -> ()
        | Error e -> failwith $"Expected GameIsOver, got {e}"

    [<Then>]
    member _.``attempting to end the phase fails with GameIsOver`` () =
        match apply (requireState ()) EndPhase with
        | Ok _ -> failwith "Expected Error GameIsOver"
        | Error GameIsOver -> ()
        | Error e -> failwith $"Expected GameIsOver, got {e}"
