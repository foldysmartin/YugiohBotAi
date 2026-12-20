# Separate mechanical Board from Duel orchestration

## Status

Accepted (retrospective)

## Context

A Yu-Gi-Oh engine must track both a mechanical board snapshot (zones, life points, phase, turn, chain card ids, visibility) and orchestration that is not “just the board”: who may answer, pending input during effect resolution, open chain links with resolve bodies, effect hooks, and timing windows (Pass-yield, auto-skip, phase machines).

Those concerns change at different rates and for different reasons. Mixing them into one mutable blob makes it hard to reason about legal mutations, to replay or inspect history, and to keep timing logic separate from zone updates.

The codebase already splits this:

- `YugiohBot.Board` owns `BoardState` and mutates it only through `Board.apply` with `Event` lists.
- `YugiohBot.Duel` owns `DuelState` (`Board` + `RecentEvents`, read oldest first through `Duel.eventHistory`, + orchestration fields) and the player-facing loop `createGame` / `actions` / `apply`.
- Timing flows are documented in `docs/duel/*.puml` (e.g. Main Phase 1 treats `Board.apply` as a mechanical black box).

## Decision

Keep a strict separation:

1. **Board** is the pure mechanical snapshot. Zones, LP, phase, turn, chain ids, and visibility change only via `Board.apply`.
2. **Duel** owns orchestration: answering player, pending resolution, chain resolve bodies, effects map, timing windows, and the public API used by GameLoop, Console, and tests.
3. Prefer `Duel.answeringPlayer` over reading orchestration fields ad hoc.
4. Do not coordinate timing or cross-action effect flow with process-global flags (see also ADR 0004).

## Consequences

- Contributors can reason about board changes as an event-sourced mechanical core, while timing and chains live in Duel.
- Callers outside Duel (tests, players, GameLoop) should mutate through `Duel.apply`, not `Board.apply`.
- Board stays free of effect hooks and pending-input state; Duel carries those on `DuelState` for round-trips.
- Timing diagrams in `docs/duel/` remain the place for phase-window detail; this ADR records the layer split only.
- Light enforcement: `.cursor/rules/duel-state-purity.mdc` and architecture tests that ban module-level mutable orchestration under `src/`.
