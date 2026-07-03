namespace YugiohBot.Tests.StepDefinitions

open TickSpec
open global.Xunit

type RandomDeckSteps() =

    [<Then>]
    member _.``the random deck has (.*) cards`` (count) =
        Assert.Equal(int count, StepHelpers.randomDeckForTests.Length)
