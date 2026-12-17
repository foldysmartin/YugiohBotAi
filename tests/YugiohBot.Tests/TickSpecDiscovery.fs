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

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.Cards.feature")>]
let ``Cards`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.GameLoop.feature")>]
let ``Game Loop`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.BigEye.feature")>]
let ``Big Eye`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.SpellZones.feature")>]
let ``Spell Zones`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.Forest.feature")>]
let ``Forest`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.BlueMedicine.feature")>]
let ``Blue Medicine`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.SpellTiming.feature")>]
let ``Spell Timing`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.MooyanCurry.feature")>]
let ``Mooyan Curry`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.MachineConversionFactory.feature")>]
let ``Machine Conversion Factory`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.Wasteland.feature")>]
let ``Wasteland`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.PowerOfKaishin.feature")>]
let ``Power of Kaishin`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.RaiseBodyHeat.feature")>]
let ``Raise Body Heat`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.SilverBowAndArrow.feature")>]
let ``Silver Bow and Arrow`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.SwordOfDarkDestruction.feature")>]
let ``Sword of Dark Destruction`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.EquipChain.feature")>]
let ``Equip Chain`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.ShieldAndSword.feature")>]
let ``Shield & Sword`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.Bladefly.feature")>]
let ``Bladefly`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.BuffFlipComposition.feature")>]
let ``Buff and flip composition`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.CrassClown.feature")>]
let ``Crass Clown`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.DreamClown.feature")>]
let ``Dream Clown`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.ManEaterBug.feature")>]
let ``Man-Eater Bug`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.ReaperOfTheCards.feature")>]
let ``Reaper of the Cards`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.Skelengel.feature")>]
let ``Skelengel`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.SelfReturner.feature")>]
let ``Self Returner`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.WickedWormBeast.feature")>]
let ``The Wicked Worm Beast`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.OriginalAttackDefense.feature")>]
let ``Original Attack Defense`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.SpellActivatedOnTurn.feature")>]
let ``Spell Activated On Turn`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.MothEvolution.feature")>]
let ``Moth Evolution`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.CocoonOfEvolution.feature")>]
let ``Cocoon of Evolution`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.ChainAndPass.feature")>]
let ``Chain and Pass`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.ChainPriority.feature")>]
let ``Chain Priority`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.FastActionWindows.feature")>]
let ``Fast Action Windows`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.TrapCards.feature")>]
let ``Trap Cards`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.TrapTiming.feature")>]
let ``Trap Timing`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.JustDesserts.feature")>]
let ``Just Desserts`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.ChainResolve.feature")>]
let ``Chain Resolve`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.EventHistory.feature")>]
let ``Event History`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.IllegalTurnEnded.feature")>]
let ``Illegal TurnEnded`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.FlipSummonWindows.feature")>]
let ``Flip Summon Windows`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.MidChainGameOver.feature")>]
let ``Mid-chain Game Over`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.MidChainCardInput.feature")>]
let ``Mid-chain Card Input`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.ContinuousEffects.feature")>]
let ``Continuous Effects`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.PlayerView.feature")>]
let ``Player View`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.FieldTargetFilters.feature")>]
let ``Field Target Filters`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)

[<Theory; MemberData("scenarios", "YugiohBot.Tests.Features.MctsMatch.feature")>]
let ``Mcts Match`` (scenario: XunitSerializableScenario) =
    source.RunScenario(scenario)
