# YugiohBot

F# Yu-Gi-Oh duel engine with Main Phase actions, automatic draw resolution, Battle Phase combat, and a console duel against a random AI opponent.

`createGame` lands the active player in **Main Phase** on turn 1 (no opening draw). **EnterEndPhase** swaps players, increments the turn, and auto-draws for the new active player. Draw and Standby resolve internally — there is no public `Draw` or `EndPhase` action.

Full rules, public API, and mandatory test scenarios are defined in [spec.md](spec.md).

## Projects

| Project | Role |
|---------|------|
| `YugiohBot.Duel` | Core game types and logic (`createGame`, `actions`, `apply`) |
| `YugiohBot.CardEffects` | Card construction (`monsterCard`) |
| `YugiohBot.Cards` | Card pool, deck validation, and random deck build (`all`, `build`, `buildRandom`) |
| `YugiohBot.GameLoop` | Turn loop (`runDuel`) |
| `YugiohBot.RandomPlayer` | Random legal-action player |
| `YugiohBot.Console` | Interactive Human vs AI console duel |
| `YugiohBot.Tests` | TickSpec BDD scenarios (`Features/*.feature`) |

Library public APIs live in each project's `*.Public.fs` files. Internal implementation modules are not referenced across project boundaries.

## Public actions

| Action | Phase |
|--------|-------|
| `NormalSummon` / `SetMonster` | Main Phase |
| `FlipMonster` / `ChangePosition` | Main Phase |
| `EnterBattlePhase` | Main Phase (turn 2+) |
| `EnterMainPhase2` | Battle Phase |
| `EnterEndPhase` | Main Phase or Battle Phase |
| `Attack` | Battle Phase |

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

## Code coverage

Coverage uses [Coverlet](https://github.com/coverlet-coverage/coverlet) (already referenced by `YugiohBot.Tests`) and [ReportGenerator](https://github.com/danielpalme/ReportGenerator) for HTML output.

Run tests with coverage and open an HTML report:

```powershell
powershell -File scripts/coverage.ps1
```

```bash
./scripts/coverage.sh
```

Raw Cobertura output is written under `coverage/`; the HTML report is at `coverage/report/index.html`.

Coverage-only run without generating the HTML report:

```powershell
powershell -File scripts/coverage.ps1 -NoReport
```

Manual equivalent:

```bash
dotnet tool restore
dotnet test tests/YugiohBot.Tests/YugiohBot.Tests.fsproj -c Release --settings coverlet.runsettings --collect:"XPlat Code Coverage" --results-directory coverage
dotnet reportgenerator -reports:coverage/**/coverage.cobertura.xml -targetdir:coverage/report -reporttypes:Html;TextSummary
```

All behavior tests are Gherkin scenarios in `tests/YugiohBot.Tests/Features/`, executed via TickSpec:

| Feature | Covers |
|---------|--------|
| `GameSetup.feature` | Opening hands, deck validation, shuffle, zone initialization |
| `AutoDraw.feature` | Turn-1 skip and auto-draw on `EnterEndPhase` |
| `MainPhase1.feature` | Summon, set, flip, change position, phase transitions |
| `MainPhase2.feature` | Main Phase 2 actions |
| `BattlePhase.feature` | Battle Phase entry, attacks, direct attacks |
| `LifePoints.feature` | Life Point damage and depletion |
| `TributeSummon.feature` | Tribute summon and set |
| `DeckOut.feature` | Deck-out via auto-draw |
| `Actions.feature` | `actions` enumeration and error paths |
| `Cards.feature` | Card pool, deck build, random deck, summon integration |
| `GameLoop.feature` | Duel loop, retries, random players, E2E smoke |

## Console duel

Play a full duel against a random AI opponent (you are always Player 1):

```bash
dotnet run --project src/YugiohBot.Console
```

The console builds two random 40-card decks from the card pool, picks a random first player, and runs the duel. Choose actions by entering the numbered menu index. Setup failures print to stderr and exit with code 1; a completed match prints the result and exits 0.

## Solution layout

```text
YugiohBot.slnx
src/
  YugiohBot.Duel/         # Duel.Public.fs, Game.fs (internal)
  YugiohBot.CardEffects/  # CardEffects.Public.fs
  YugiohBot.Cards/        # Cards.Public.fs
  YugiohBot.GameLoop/     # GameLoop.Public.fs
  YugiohBot.RandomPlayer/ # RandomPlayer.Public.fs
  YugiohBot.Console/      # Program.fs, Display.fs, ConsolePlayer.fs
tests/
  YugiohBot.Tests/        # Features/, StepDefinitions/
```
