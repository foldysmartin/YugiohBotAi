# YugiohBot

F# Yu-Gi-Oh duel engine developed as a test project for AI

## Architecture

Architecture decisions are recorded as ADRs in [`docs/adr/`](docs/adr/README.md). Timing diagrams live in [`docs/duel/`](docs/duel/). Flow diagrams, one per user-facing flow, live in [`docs/plantuml/`](docs/plantuml/README.md).

## Projects

| Project | Role |
|---------|------|
| `YugiohBot.ValueObjects` | Numeric value objects (`Positive<'T>`) |
| `YugiohBot.Shuffle` | Deck shuffle utility |
| `YugiohBot.Board` | Mechanical board state (`BoardState`, `ZoneRow`, `Board.apply`, `BoardQueries`) |
| `YugiohBot.Duel` | Duel orchestration and public API (`createGame`, `actions`, `apply`) |
| `YugiohBot.CardEffects` | Card construction helpers (`Spell`, `Monster`, `Trap`, `Targeting`, `Filters`) |
| `YugiohBot.Cards` | Card catalog and deck build (`all`, `build`, `buildRandom`) |
| `YugiohBot.PlayerView` | Redacted observation of a duel for one player (`PlayerState`, `PlayerView.project`) |
| `YugiohBot.GameLoop` | Turn loop (`runDuel`) and the `Player` contract (`PlayerState -> Action list -> Action`) |
| `YugiohBot.RandomPlayer` | Random legal-action player (ignores its observation) |
| `YugiohBot.MctsPlayer` | Search agent (`MctsPlayer.createAgent` samples worlds and searches each), the leaf heuristic (`MctsPlayer.evaluate`, `Reward`) and the match harness (`MctsPlayer.runMatch` plays a seated duel between two agents) |
| `YugiohBot.Console` | Interactive Human vs AI console duel |
| `YugiohBot.Tests` | TickSpec BDD scenarios (`Features/*.feature`) and FsCheck properties |
| `YugiohBot.ArchitectureTests` | Structural / boundary architecture checks |

Library public APIs are published through paired `.fsi` / `.fs` signature files in each library project. Downstream code uses that surface only; unpaired implementation files are `internal`.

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
| `GameLoop.feature` | Duel loop, illegal actions fail the duel, random players, E2E smoke |
| `PlayerView.feature` | What each player may observe: own cards, redacted opponent cards, deck looks, observed events |
| `MctsMatch.feature` | Seated matches (`runMatch`), the search agent's determinism, default budget and all-worlds-discarded fallback |

## GitHub Actions workflows

Two workflows run on pull requests to `main`:

- `PR` (`.github/workflows/pr.yml`, job `build-test-coverage`): Release build with warnings as errors, whole-solution tests, then `scripts/coverage.sh`. The coverage report is uploaded as the `coverage-report` artifact and the summary is added to the job summary.
- `Mutation` (`.github/workflows/mutation.yml`, job `mutation`): mutation testing with [Mutato](https://mutato.dev), uploaded as the `mutation-report` artifact.

Mutato mutates the changed F# files in the five mutable libraries (Duel, CardEffects, Cards, GameLoop, RandomPlayer), scores each changed file, and fails the PR when a score is below `thresholds.break` in `.mutato/config.json`. The job is skipped when no such file changed. Mutato's own `--since` is not used because it only detects C# changes; `scripts/mutate-changed.sh` passes the changed files with `--files` instead.

The workflow diffs each PR against the base sha resolved by `scripts/resolve-mutation-base.sh`. For a stacked PR that is the parent layer's head, so a layer mutates only the files it changed. For a PR that is not stacked, or the bottom layer, it is the tip of the target branch, as before. With GitHub native stacks `github.base_ref` is the stack base for every layer, so the sha comes from `github.event.pull_request.base.sha` instead.

A stacked layer above position 1 whose base sha equals the stack base sha fails the job with "Stack parent base not resolved" rather than silently running the slow full diff.

Run it locally against `main`, or against any ref or sha:

```bash
dotnet tool restore
scripts/mutate-changed.sh origin/main
scripts/check-mutation-ratchet.sh origin/main
scripts/mutate-changed.sh <parent-sha>
```

Ratchet rule: `thresholds.break` may only be raised, never lowered. The `Mutation` workflow runs `scripts/check-mutation-ratchet.sh` against the same resolved base, so each stacked layer is checked against its parent, and fails if the value dropped.

## Console duel

The console is an [Argu](https://github.com/fsprojects/Argu) 6.2.5 shell. With no subcommand it plays `duel`:

```bash
dotnet run --project src/YugiohBot.Console                    # same as `duel`
dotnet run --project src/YugiohBot.Console -- duel
dotnet run --project src/YugiohBot.Console -- demo <normal-spell|field-spell|equip-spell|moth|trap> [--seed N]
dotnet run --project src/YugiohBot.Console -- help
```

`duel` plays a full duel against a random AI opponent (you are always Player 1): it builds two random 40-card decks from the card pool, picks a random first player, and runs the duel. Choose actions by entering the numbered menu index. `demo` starts a practice scenario against a passive opponent; `--seed` (default 42) seeds the scenario's RNG.

Exit codes: `0` success (a completed duel or demo), `1` help or a parse/usage error (unknown subcommand, bad `--seed`, `demo` without exactly one scenario) or an unfinished duel, `2` setup failure (`DeckError` or `SetupError`, printed to stderr).

## Search agent

`MctsPlayer.createAgent config` returns an `Agent` to seat in `MctsPlayer.runMatch`. At each decision
with more than one legal action it:

1. derives a decision seed from `config.Seed` and the decision index, and one seed per world from it
   (a fixed SplitMix64 mixer, so the same seed gives the same choices on every run and machine);
2. samples `WorldsPerDecision` worlds from the true state: the opponent's unseen hand cards and deck are
   reshuffled together and dealt back (hand cards the agent can see stay put), and the agent's own deck
   is reshuffled;
3. runs `IterationsPerDecision` MCTS iterations in each world, in parallel: UCB1 selection
   (c = 1.41) with negamax rewards, one expansion per iteration, a uniform random playout capped at 60
   plies from the root, and `MctsPlayer.evaluate` of the agent's `PlayerView.project` at the leaf;
4. sums root visit counts per legal action across worlds and returns the most visited, ties to the
   earliest legal action. A world in which an action fails to apply is discarded; if every world is
   discarded the first legal action is returned.

`MctsPlayer.defaultConfig` is 1000 iterations per world, 4 worlds and seed 42. Sampling draws the
opponent's hidden cards from their real remaining cards, so the agent knows which cards are left even
if not where; quote its strength with that caveat. The flow is drawn in
[`ai-match`](docs/plantuml/flows/ai-match.puml); the planned learned evaluator is in
[`docs/ai/phase-2-learned-evaluator.md`](docs/ai/phase-2-learned-evaluator.md).

## Solution layout

```text
YugiohBot.slnx
src/
  YugiohBot.ValueObjects/
  YugiohBot.Shuffle/
  YugiohBot.Board/
  YugiohBot.Duel/
  YugiohBot.CardEffects/
  YugiohBot.Cards/
  YugiohBot.PlayerView/
  YugiohBot.GameLoop/
  YugiohBot.RandomPlayer/
  YugiohBot.MctsPlayer/
  YugiohBot.Console/
tests/
  YugiohBot.Tests/              # Features/, StepDefinitions/, Property/
  YugiohBot.ArchitectureTests/
docs/
  adr/
  duel/
  plantuml/
```
