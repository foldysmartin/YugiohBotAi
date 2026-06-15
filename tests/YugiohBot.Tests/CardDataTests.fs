module CardDataTests

open Xunit
open YugiohBot.CardData
open YugiohBot.Duel

let private emptyState =
    {
        ActivePlayer = Player1
        TurnNumber = 1
        Phase = StandbyPhase
        Zones = Map.empty
        GameOver = None
    }

[<Fact>]
let ``Two monsterCard calls with same stats have different ids`` () =
    let card1 = monsterCard "Dragon" 2000 1500 4
    let card2 = monsterCard "Dragon" 2000 1500 4
    Assert.NotEqual(card1.id, card2.id)

[<Fact>]
let ``monsterCard info matches Monster stats`` () =
    let card = monsterCard "Dragon" 2000 1500 4
    let (Monster (name, attack, defense, level)) = card.info
    Assert.Equal("Dragon", name)
    Assert.Equal(2000, attack)
    Assert.Equal(1500, defense)
    Assert.Equal(4, level)

[<Fact>]
let ``monsterCard actions returns empty list`` () =
    let card = monsterCard "Dragon" 2000 1500 4
    Assert.Empty(card.actions emptyState)

[<Fact>]
let ``monsterCard apply with NoOp returns Ok unchanged state`` () =
    let card = monsterCard "Dragon" 2000 1500 4
    match card.apply emptyState NoOp with
    | Ok result ->
        Assert.Equal(emptyState.ActivePlayer, result.ActivePlayer)
        Assert.Equal(emptyState.TurnNumber, result.TurnNumber)
        Assert.Equal(emptyState.Phase, result.Phase)
        Assert.Equal(emptyState.GameOver, result.GameOver)
    | Error _ -> failwith "Expected Ok"
