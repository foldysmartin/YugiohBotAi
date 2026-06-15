module ApplyIllegalActionTests

open Xunit
open YugiohBot.Duel
open YugiohBot.CardData
open StepHelpers

let private validDeck =
    List.init 10 (fun i -> monsterCard $"Card{i}" 100 100 1)

let private gameFromCreateGame () =
    match createGame Player1 validDeck validDeck with
    | Ok state -> state
    | Error e -> failwith $"Expected Ok, got Error {e}"

let private drawPhaseState deckCount handCount =
    let deck = List.init deckCount (fun i -> monsterCard $"Deck{i}" 100 100 1)
    let hand = List.init handCount (fun i -> monsterCard $"Hand{i}" 100 100 1)

    {
        ActivePlayer = Player1
        TurnNumber = 2
        Phase = DrawPhase
        Zones = buildZones Player1 deck hand
        GameOver = None
    }

[<Fact>]
let ``Draw in StandbyPhase returns ActionNotAvailable Draw`` () =
    let state = gameFromCreateGame ()
    Assert.Equal(StandbyPhase, state.Phase)

    match apply state Draw with
    | Ok _ -> failwith "Expected Error (ActionNotAvailable Draw)"
    | Error (ActionNotAvailable Draw) -> ()
    | Error e -> failwith $"Expected ActionNotAvailable Draw, got {e}"

[<Fact>]
let ``EndPhase in DrawPhase returns ActionNotAvailable EndPhase`` () =
    let state = drawPhaseState 3 2

    match apply state EndPhase with
    | Ok _ -> failwith "Expected Error (ActionNotAvailable EndPhase)"
    | Error (ActionNotAvailable EndPhase) -> ()
    | Error e -> failwith $"Expected ActionNotAvailable EndPhase, got {e}"

[<Fact>]
let ``GameIsOver is returned before ActionNotAvailable`` () =
    let state =
        { drawPhaseState 3 2 with
            GameOver = Some (Player2, DeckOut Player1) }

    match apply state Draw with
    | Ok _ -> failwith "Expected Error GameIsOver"
    | Error GameIsOver -> ()
    | Error e -> failwith $"Expected GameIsOver, got {e}"

    match apply state EndPhase with
    | Ok _ -> failwith "Expected Error GameIsOver"
    | Error GameIsOver -> ()
    | Error e -> failwith $"Expected GameIsOver, got {e}"
