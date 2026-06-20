namespace YugiohBot.Tests.StepDefinitions

open TickSpec
open global.Xunit
open YugiohBot.Duel
open YugiohBot.CardData
open StepHelpers

type CardDataSteps() =
    let mutable card: Card option = None
    let mutable card1: Card option = None
    let mutable card2: Card option = None
    let mutable stateBefore: GameState option = None
    let mutable stateAfter: GameState option = None

    let emptyState =
        {
            ActivePlayer = Player1
            TurnNumber = 1
            Phase = MainPhase1
            Zones = Map.empty
            LifePoints = defaultLifePoints
            GameOver = None
        }

    [<When>]
    member _.``two monster cards are created with the same stats`` () =
        card1 <- Some (monsterCard "Dragon" 2000 1500 4)
        card2 <- Some (monsterCard "Dragon" 2000 1500 4)

    [<Given>]
    member _.``a monster card "(.*)" with (.*) ATK (.*) DEF level (.*)`` (name, attack, defense, level) =
        card <- Some (monsterCard name (int attack) (int defense) (int level))

    [<When>]
    member _.``the card applies NoOp to an empty game state`` () =
        stateBefore <- Some emptyState

        match card with
        | Some c ->
            match c.apply emptyState NoOp with
            | Ok next -> stateAfter <- Some next
            | Error e -> failwith $"Expected Ok from NoOp, got Error {e}"
        | None -> failwith "No card in context"

    [<Then>]
    member _.``the cards have different ids`` () =
        match card1, card2 with
        | Some c1, Some c2 -> Assert.NotEqual(c1.id, c2.id)
        | _ -> failwith "Expected two cards in context"

    [<Then>]
    member _.``the card info matches "(.*)" (.*) (.*) (.*)`` (name, attack, defense, level) =
        match card with
        | Some c ->
            match c.info with
            | CardInfo.Monster (cardName, cardAttack, cardDefense, cardLevel) ->
                Assert.Equal(name, cardName)
                Assert.Equal(int attack, cardAttack)
                Assert.Equal(int defense, cardDefense)
                Assert.Equal(int level, cardLevel)
            | _ -> failwith "Expected monster card info"
        | None -> failwith "No card in context"

    [<Then>]
    member _.``the card has no available actions`` () =
        match card with
        | Some c -> Assert.Empty(c.actions emptyState)
        | None -> failwith "No card in context"

    [<Then>]
    member _.``the game state is unchanged`` () =
        match stateBefore, stateAfter with
        | Some before, Some after ->
            Assert.Equal(before.ActivePlayer, after.ActivePlayer)
            Assert.Equal(before.TurnNumber, after.TurnNumber)
            Assert.Equal(before.Phase, after.Phase)
            Assert.Equal(before.GameOver, after.GameOver)
        | _ -> failwith "Expected before and after states in context"
