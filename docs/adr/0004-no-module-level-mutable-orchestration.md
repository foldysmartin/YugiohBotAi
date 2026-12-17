# No module-level mutable duel orchestration

## Status

Accepted (retrospective)

## Context

Timing windows, chains, and mid-effect input need coordination across `Duel.apply` calls. A common shortcut is module-level `let mutable` or process-global flags (“we are in a fast window”, “skip this trigger”) so distant functions can cooperate without threading state.

That makes duels non-reentrant, hard to test in parallel, and opaque to callers: the “real” state is no longer just `DuelState`. It also fights the Board/Duel split (ADR 0001), where mechanical and orchestration data should travel with the snapshot.

The engine already carries orchestration on `DuelState` (`AnsweringPlayer`, `PendingResolution`, `Chain`, `Effects`) and updates it through Duel pipelines (e.g. chain / battle controllers).

## Decision

1. Do **not** use module-level `let mutable` in `src/` libraries for duel or effect orchestration.
2. Do **not** gate triggers or cross-action coordination with process-global flags.
3. Keep timing windows, chains, and effect resolution coordinated via fields and continuations on the duel/game state passed through Duel (pending resolution, answering player, etc.). Every `PendingResolution` continuation is a `Resume` (`GameState -> Result<GameState, DuelError>`) that takes the state to resume from as an argument ([ADR 0008](0008-state-parametric-continuations.md)).
4. Mutate zones, LP, phase, turn, chain ids, and visibility only via `Board.apply` (from Duel internals), not via ambient mutable board copies.

## Consequences

- Every meaningful duel step is a pure-enough transition on an explicit state value, which suits GameLoop, bots, and TickSpec setups.
- Pipelines must thread and return updated state; there is no hidden “current duel” singleton.
- Contributors cannot stash cross-call flags in modules; they must extend `PendingResolution` or related orchestration types when new pauses are needed.
- Light enforcement: `.cursor/rules/duel-state-purity.mdc` and `YugiohBot.ArchitectureTests` (`NoModuleLevelMutable under src libraries`), which scans library `.fs` files for `let mutable`.
