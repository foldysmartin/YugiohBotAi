module TickSpecDiscovery

open TickSpec.Xunit
open Xunit

let source = AssemblyStepDefinitionsSource(System.Reflection.Assembly.GetExecutingAssembly())

let scenarios resourceName =
    source.ScenariosFromEmbeddedResource resourceName |> MemberData.ofScenarios

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.GameSetup.feature")>]
let ``Game Setup`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.AutoDraw.feature")>]
let ``Automatic Draw`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.DeckOut.feature")>]
let ``Deck-Out`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.MainPhase1.feature")>]
let ``Main Phase 1`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.Actions.feature")>]
let ``Available Actions`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.BattlePhase.feature")>]
let ``Battle Phase`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.MainPhase2.feature")>]
let ``Main Phase 2`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.LifePoints.feature")>]
let ``Life Points`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.TributeSummon.feature")>]
let ``Tribute Summon`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.Catalog.feature")>]
let ``Catalog`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.DeckBuilder.feature")>]
let ``Deck Builder`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.GameLoop.feature")>]
let ``Game Loop`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)
