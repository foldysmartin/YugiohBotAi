module ApplyDeckOutTests

open Xunit
open YugiohBot.Duel
open YugiohBot.CardData
open StepHelpers

let private drawPhaseState activePlayer deckCount handCount =
    let deck = List.init deckCount (fun i -> monsterCard $"Deck{i}" 100 100 1)
    let hand = List.init handCount (fun i -> monsterCard $"Hand{i}" 100 100 1)

    {
        ActivePlayer = activePlayer
        TurnNumber = 2
        Phase = DrawPhase
        Zones = buildZones activePlayer deck hand
        GameOver = None
    }

[<Fact>]
let ``Draw on empty deck sets GameOver with opponent as winner`` () =
    let state = drawPhaseState Player1 0 5

    match apply state Draw with
    | Ok next ->
        Assert.Equal(Some (Player2, DeckOut Player1), next.GameOver)
    | Error e -> failwith $"Expected Ok, got Error {e}"

[<Fact>]
let ``Draw on empty deck leaves phase and zones unchanged`` () =
    let state = drawPhaseState Player1 0 5

    match apply state Draw with
    | Ok next ->
        Assert.Equal(DrawPhase, next.Phase)
        Assert.Equal(0, deckCount next Player1)
        Assert.Equal(5, handCount next Player1)
        Assert.Equal(0, deckCount next Player2)
        Assert.Equal(0, handCount next Player2)
    | Error e -> failwith $"Expected Ok, got Error {e}"

[<Fact>]
let ``Draw on empty deck returns Ok not Error`` () =
    let state = drawPhaseState Player2 0 3

    match apply state Draw with
    | Ok next ->
        Assert.Equal(Some (Player1, DeckOut Player2), next.GameOver)
        Assert.Empty(actions next)
    | Error e -> failwith $"Expected Ok, got Error {e}"
