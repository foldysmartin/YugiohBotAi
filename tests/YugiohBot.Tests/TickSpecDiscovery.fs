module TickSpecDiscovery

open TickSpec.Xunit
open Xunit

let source = AssemblyStepDefinitionsSource(System.Reflection.Assembly.GetExecutingAssembly())

let scenarios resourceName =
    source.ScenariosFromEmbeddedResource resourceName |> MemberData.ofScenarios

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.GameSetup.feature")>]
let ``Game Setup`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.StandbyPhase.feature")>]
let ``Standby Phase`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.DrawPhase.feature")>]
let ``Draw Phase`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.DeckOut.feature")>]
let ``Deck-Out`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)
