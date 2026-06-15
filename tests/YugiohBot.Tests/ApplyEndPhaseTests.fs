module ApplyEndPhaseTests

open Xunit
open YugiohBot.Duel
open YugiohBot.CardData

let private validDeck =
    List.init 10 (fun i -> monsterCard $"Card{i}" 100 100 1)

let private gameFromCreateGame () =
    match createGame Player1 validDeck validDeck with
    | Ok state -> state
    | Error e -> failwith $"Expected Ok, got Error {e}"

let private stateWithPhase phase =
    { gameFromCreateGame () with Phase = phase }

[<Fact>]
let ``EndPhase in Standby moves to MainPhase`` () =
    let state = gameFromCreateGame ()
    Assert.Equal(StandbyPhase, state.Phase)

    match apply state EndPhase with
    | Ok next ->
        Assert.Equal(MainPhase, next.Phase)
        Assert.Empty(actions next)
    | Error e -> failwith $"Expected Ok, got Error {e}"

[<Fact>]
let ``EndPhase in DrawPhase returns ActionNotAvailable`` () =
    let state = stateWithPhase DrawPhase

    match apply state EndPhase with
    | Ok _ -> failwith "Expected Error (ActionNotAvailable EndPhase)"
    | Error (ActionNotAvailable EndPhase) -> ()
    | Error e -> failwith $"Expected ActionNotAvailable EndPhase, got {e}"

[<Fact>]
let ``Any action when GameOver returns GameIsOver`` () =
    let state =
        { gameFromCreateGame () with
            GameOver = Some (Player2, DeckOut Player1) }

    match apply state Draw with
    | Ok _ -> failwith "Expected Error GameIsOver"
    | Error GameIsOver -> ()
    | Error e -> failwith $"Expected GameIsOver, got {e}"

    match apply state EndPhase with
    | Ok _ -> failwith "Expected Error GameIsOver"
    | Error GameIsOver -> ()
    | Error e -> failwith $"Expected GameIsOver, got {e}"

[<Fact>]
let ``Action not in actions returns ActionNotAvailable`` () =
    let state = stateWithPhase MainPhase

    match apply state EndPhase with
    | Ok _ -> failwith "Expected Error (ActionNotAvailable EndPhase)"
    | Error (ActionNotAvailable EndPhase) -> ()
    | Error e -> failwith $"Expected ActionNotAvailable EndPhase, got {e}"

    match apply state Draw with
    | Ok _ -> failwith "Expected Error (ActionNotAvailable Draw)"
    | Error (ActionNotAvailable Draw) -> ()
    | Error e -> failwith $"Expected ActionNotAvailable Draw, got {e}"
