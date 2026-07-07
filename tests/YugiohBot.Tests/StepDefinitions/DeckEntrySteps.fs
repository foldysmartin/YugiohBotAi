namespace YugiohBot.Tests.StepDefinitions

open TickSpec
open YugiohBot.Cards

type DeckEntrySteps() =

    [<Given>]
    member _.``a deck entry list with (.*) Skull Servant cards`` (count) =
        let skullServant =
            Cards.all
            |> List.find (fun definition -> CardDefinition.key definition = "SkullServant")

        StepHelpers.deckEntryList <- List.init (int count) (fun _ -> skullServant)
