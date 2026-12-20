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
| `YugiohBot.Console` | Interactive Human vs AI console duel, `demo` scenarios, `mcts-match` and the `benchmark` |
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
dotnet run --project src/YugiohBot.Console -- mcts-match [--seed N] [--first-player 1|2] [--iterations N] [--worlds N]
dotnet run -c Release --project src/YugiohBot.Console -- benchmark <quick|full> [--seed N] [--first-player 1|2] [--iterations N] [--worlds N]
dotnet run --project src/YugiohBot.Console -- help
```

`duel` plays a full duel against a random AI opponent (you are always Player 1): it builds two random 40-card decks from the card pool, picks a random first player, and runs the duel. Choose actions by entering the numbered menu index. `demo` starts a practice scenario against a passive opponent; `--seed` (default 42) seeds the scenario's RNG.

Exit codes: `0` success (a completed duel, demo, match or benchmark; a `quick` benchmark never gates), `1` help or a parse/usage error (unknown subcommand, bad `--seed`, a numeric option below 1, `--first-player` other than 1 or 2, `demo` without exactly one scenario, `benchmark` without `quick` or `full`) or an unfinished duel, `2` setup failure (`DeckError` or `SetupError`, printed to stderr), `3` a `benchmark full` whose target lower bound is below 0.60.

`mcts-match` plays one duel with the search agent in Player 1's seat against a random agent seeded `seed + 1`; decks and the setup come from `Random seed`. Defaults: `--seed 42`, `--first-player 1`, `--iterations 50`, `--worlds 4`. Its stdout is the same for the same arguments. `--timing` adds a decision count and search time on stderr.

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

`MctsPlayer.defaultConfig` is 50 iterations per world (the pilot-adjusted budget, see [Benchmark](#benchmark)), 4 worlds and seed 42. Sampling draws the
opponent's hidden cards from their real remaining cards, so the agent knows which cards are left even
if not where; quote its strength with that caveat. The flow is drawn in
[`ai-match`](docs/plantuml/flows/ai-match.puml); the planned learned evaluator is in
[`docs/ai/phase-2-learned-evaluator.md`](docs/ai/phase-2-learned-evaluator.md).

## Benchmark

`benchmark quick|full` measures the search agent against a random agent. A match is one duel. For pair
`i` in `0 .. pairs-1` (25 pairs for `quick`, 500 for `full`; 50 and 1,000 duels) the setup RNG is
`Random (seed + i)`: it builds both decks and, unless `--first-player` is given, picks the first player.
The pair plays two duels with the same decks and first player, the two agents swapping seats. Two phases
run over the same pairs:

1. **Calibration**: two random agents (`Random (pairSeed * 2)` and `Random (pairSeed * 2 + 1)`); the win
   rate of the first should be about 0.5. If its two-sided 95% Wilson interval excludes 0.5 a warning is
   printed.
2. **Target**: the search agent (`Seed = pairSeed`) against a random agent (`Random (pairSeed * 2 + 1)`).

Progress is printed every 10 pairs; the summary lists duels, pairs, wins, rate, the one-sided 95% Wilson
lower bound (`z = 1.645`), the budget, the seed, wall time and the verdict. `full` exits `3` when the
target lower bound is below 0.60; `quick` never gates. The same seed gives the same numbers (not the wall
time). Run it from a Release build:

```bash
dotnet run -c Release --project src/YugiohBot.Console -- benchmark quick --seed 42
dotnet run -c Release --project src/YugiohBot.Console -- benchmark full --seed 42
```

The search samples the opponent's real remaining cards, so the win rate overstates fair-play strength;
quote it with that caveat.

### Pilot and chosen budget

Measured on a 12-thread AMD Ryzen 5 3600 (6 cores), Release build, .NET 10, search worlds running on
parallel threads:

| Run | Result |
|---|---|
| 10 `mcts-match` duels, seeds 42..51, 1000 iterations x 4 worlds | 218 s per duel (94 to 494 s), 45 searched-seat decisions per duel, 4.8 s per decision (3.7 to 6.0 s) |
| Extrapolated `benchmark full` at 1000 x 4 | 1,000 duels x 218 s = about 60 hours, far over the 8 hour limit |
| `benchmark quick`, 100 x 4 | 50/50 target wins, lower bound 0.949, 39 min (about 38 s per duel), so `full` would take about 10.5 hours |
| `benchmark quick`, 50 x 4 | 50/50 target wins, lower bound 0.949, 21.6 min (about 25 s per target duel), so `full` takes about 7 hours |

The per-decision cost does not fall linearly with the iteration count (100 iterations still cost about
0.9 s per decision on seed 42), and weaker search plays longer duels, so the budget was chosen by
timing `quick` rather than by scaling the pilot. The default is therefore **50 iterations x 4 worlds**
(`MctsPlayer.defaultConfig`, and the console defaults): the duel count stays at 1,000 and only the
budget shrank, iterations first. The pilot did not split fast-window decisions from the others.
The calibration run is deterministic across budgets (24/50, two-sided interval 0.348 to 0.615).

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
