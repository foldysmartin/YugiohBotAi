# Behavioural tests are TickSpec scenarios through the Duel API

## Status

Accepted (retrospective)

## Context

The duel engine’s value is player-visible behaviour: zones, life points, phase, turn, legal actions, chain membership, and timing windows. Unit tests against internal modules tend to freeze private shapes and to bypass the same entry points GameLoop and Console use.

The project needs a single behavioural contract that:

- reads like game rules (Gherkin),
- mutates state only through the public duel facade,
- asserts outcomes a player (or bot) could observe.

TickSpec already runs `.feature` files under `tests/YugiohBot.Tests/Features/` via step definitions. Architecture tests can forbid `Board.apply` under `tests/`, pushing all board mutation through `Duel.createGame` / `createOnGoingGame` / `Duel.apply`.

## Decision

1. **Primary behavioural specs** are TickSpec `.feature` files in `tests/YugiohBot.Tests/Features/`, with steps in `StepDefinitions/` (plus `StepHelpers.fs`).
2. **Mutation** in tests goes only through `Duel.createGame`, `Duel.createOnGoingGame`, and `Duel.apply`. Do not call `Board.apply` from tests.
3. **Reads** may use `BoardQueries` or `DuelState.Board` fields. Detect fast windows by `Pass` in `Duel.actions`, not by inspecting pending-resolution internals.
4. Assert **player-visible** outcomes. Do not assert empty auto-skipped windows or automatic Damage Step sub-steps.
5. Do not add `*Tests.fs` modules with `[<Fact>]` / `[<Theory>]` that assert engine behaviour. `TickSpecDiscovery.fs` uses xUnit only as the scenario runner.
6. **Optional** FsCheck property tests under `Property/*.fs` may assert cross-cutting invariants, still only via Duel APIs — not as a substitute for feature scenarios.
7. Register new feature files in `TickSpecDiscovery.fs` and `YugiohBot.Tests.fsproj`.

## Consequences

- Behavioural coverage stays aligned with the public API used by GameLoop, RandomPlayer, and Console.
- Refactors of internal Duel/Board modules do not require rewriting scenarios unless observable behaviour changes.
- Given-state setup is heavier (skeletons + `createOnGoingGame` to rebind effects) than direct board mutation.
- Light enforcement: `.cursor/rules/bdd-feature-tests.mdc` and `YugiohBot.ArchitectureTests` (`NoBoardApplyCalls under tests`).
- `YugiohBot.ArchitectureTests` remains a separate project for structural invariants (see ADR 0007), not for duel rules.
