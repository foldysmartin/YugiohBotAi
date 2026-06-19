# YugiohBot

F# Yu-Gi-Oh duel engine with Main Phase actions, automatic draw resolution, and a Battle Phase stub (no combat).

`createGame` lands the active player in **Main Phase** on turn 1 (no opening draw). **EnterEndPhase** swaps players, increments the turn, and auto-draws for the new active player. Draw and Standby resolve internally — there is no public `Draw` or `EndPhase` action.

Full rules, public API, and mandatory test scenarios are defined in [spec.md](spec.md).

## Projects

| Project | Role |
|---------|------|
| `YugiohBot.Duel` | Core game types and logic (`createGame`, `actions`, `apply`) |
| `YugiohBot.CardData` | Card construction (`monsterCard`) |
| `YugiohBot.Tests` | TickSpec BDD scenarios (`Features/*.feature`) |

Public API is exposed only through `YugiohBot.Duel/Duel.fs` and `YugiohBot.CardData/CardData.fs`. All other modules are internal.

## Public actions

| Action | Phase |
|--------|-------|
| `NormalSummon` / `SetMonster` | Main Phase |
| `FlipMonster` / `ChangePosition` | Main Phase |
| `EnterBattlePhase` | Main Phase (turn 2+) |
| `EnterEndPhase` | Main Phase or Battle Phase |

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (`dotnet --version` should report 10.x)

## Build

```bash
dotnet build
```

Release build:

```bash
dotnet build -c Release
```

## Test

```bash
dotnet test
```

Release test run:

```bash
dotnet test -c Release
```

All behavior tests are Gherkin scenarios in `tests/YugiohBot.Tests/Features/`, executed via TickSpec:

| Feature | Covers |
|---------|--------|
| `GameSetup.feature` | Opening hands, deck validation, zone initialization |
| `AutoDraw.feature` | Turn-1 skip and auto-draw on `EnterEndPhase` |
| `MainPhase.feature` | Summon, set, flip, change position, phase transitions, Battle stub |
| `DeckOut.feature` | Deck-out via auto-draw |
| `Actions.feature` | `actions` enumeration and error paths |
| `CardData.feature` | Card construction |

## Solution layout

```text
YugiohBot.sln
src/
  YugiohBot.Duel/       # Types.fs, Game.fs (internal), Duel.fs (public)
  YugiohBot.CardData/   # Cards.fs (internal), CardData.fs (public)
tests/
  YugiohBot.Tests/      # Features/, StepDefinitions/
```
