module DuelFacadeTests

open Xunit
open YugiohBot.Duel
open YugiohBot.CardData

[<Fact>]
let ``Player1 and Player2 exist`` () =
    let _ = Player1
    let _ = Player2
    ()

[<Fact>]
let ``GameAction.Draw exists`` () =
    let _ = Draw
    ()

[<Fact>]
let ``createGame with valid decks returns Ok`` () =
    let deck = List.init 10 (fun i -> monsterCard $"Card{i}" 100 100 1)
    let result = createGame Player1 deck deck

    match result with
    | Ok state ->
        Assert.Equal(Player1, state.ActivePlayer)
        Assert.Equal(1, state.TurnNumber)
        Assert.Equal(StandbyPhase, state.Phase)
        Assert.Equal(5, state.Zones.[Player1].Hand.Length)
        Assert.Equal(5, state.Zones.[Player1].Deck.Length)
        Assert.Equal(5, state.Zones.[Player2].Hand.Length)
        Assert.Equal(5, state.Zones.[Player2].Deck.Length)
        Assert.Equal(None, state.GameOver)
    | Error e -> failwith $"Expected Ok, got Error {e}"

[<Fact>]
let ``createGame rejects deck with fewer than 5 cards`` () =
    let smallDeck = List.init 4 (fun i -> monsterCard $"Card{i}" 100 100 1)
    let validDeck = List.init 10 (fun i -> monsterCard $"Card{i}" 100 100 1)
    let result = createGame Player1 smallDeck validDeck

    match result with
    | Error (DeckTooSmall (Player1, 5, 4)) -> ()
    | _ -> failwith "Expected DeckTooSmall (Player1, 5, 4)"

[<Fact>]
let ``createGame does not modify caller deck lists`` () =
    let deck = List.init 10 (fun i -> monsterCard $"Card{i}" 100 100 1)
    let originalLength = deck.Length
    let _ = createGame Player1 deck deck |> ignore
    Assert.Equal(originalLength, deck.Length)
