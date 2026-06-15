module ActionsTests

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
let ``createGame in StandbyPhase offers EndPhase`` () =
    let state = gameFromCreateGame ()
    Assert.Equal(StandbyPhase, state.Phase)
    Assert.Equal<GameAction list>([ EndPhase ], actions state)

[<Fact>]
let ``DrawPhase when game is not over offers Draw`` () =
    let state = stateWithPhase DrawPhase
    Assert.Equal<GameAction list>([ Draw ], actions state)

[<Fact>]
let ``MainPhase offers no actions`` () =
    let state = stateWithPhase MainPhase
    Assert.Empty(actions state)

[<Fact>]
let ``GameOver offers no actions regardless of phase`` () =
    for phase in [ DrawPhase; StandbyPhase; MainPhase ] do
        let state =
            { stateWithPhase phase with
                GameOver = Some (Player2, DeckOut Player1) }

        Assert.Empty(actions state)

[<Fact>]
let ``DrawPhase with empty deck still offers Draw`` () =
    let state =
        { gameFromCreateGame () with
            Phase = DrawPhase
            Zones =
                Map.ofList [
                    Player1, { Deck = []; Hand = validDeck |> List.take 5 }
                    Player2, { Deck = validDeck |> List.skip 5; Hand = validDeck |> List.take 5 }
                ] }

    Assert.Equal<GameAction list>([ Draw ], actions state)
