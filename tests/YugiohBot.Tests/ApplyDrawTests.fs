module ApplyDrawTests

open Xunit
open YugiohBot.Duel
open YugiohBot.CardData
open StepHelpers

let private validDeck =
    List.init 10 (fun i -> monsterCard $"Card{i}" 100 100 1)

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
let ``Draw removes deck head and adds to hand`` () =
    let state = drawPhaseState 3 2

    match apply state Draw with
    | Ok next ->
        Assert.Equal(2, deckCount next Player1)
        Assert.Equal(3, handCount next Player1)
    | Error e -> failwith $"Expected Ok, got Error {e}"

[<Fact>]
let ``Draw in DrawPhase moves to StandbyPhase`` () =
    let state = drawPhaseState 3 2

    match apply state Draw with
    | Ok next ->
        Assert.Equal(StandbyPhase, next.Phase)
        Assert.Equal<GameAction list>([ EndPhase ], actions next)
    | Error e -> failwith $"Expected Ok, got Error {e}"
