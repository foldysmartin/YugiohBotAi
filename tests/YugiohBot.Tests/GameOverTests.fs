module GameOverTests

open Xunit
open YugiohBot.Duel
open YugiohBot.CardData
open StepHelpers

let private terminalState () =
    let hand = List.init 5 (fun i -> monsterCard $"Hand{i}" 100 100 1)

    {
        ActivePlayer = Player1
        TurnNumber = 2
        Phase = DrawPhase
        Zones = buildZones Player1 [] hand
        GameOver = Some (Player2, DeckOut Player1)
    }

[<Fact>]
let ``actions on terminal state returns empty list`` () =
    Assert.Empty(actions (terminalState ()))

[<Fact>]
let ``apply Draw on terminal state returns GameIsOver`` () =
    match apply (terminalState ()) Draw with
    | Ok _ -> failwith "Expected Error GameIsOver"
    | Error GameIsOver -> ()
    | Error e -> failwith $"Expected GameIsOver, got {e}"

[<Fact>]
let ``apply EndPhase on terminal state returns GameIsOver`` () =
    match apply (terminalState ()) EndPhase with
    | Ok _ -> failwith "Expected Error GameIsOver"
    | Error GameIsOver -> ()
    | Error e -> failwith $"Expected GameIsOver, got {e}"
