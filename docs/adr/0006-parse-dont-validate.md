# Prefer discriminated unions so invalid states are hard to represent

## Status

Accepted (retrospective)

## Context

A duel engine constantly deals with phases, battle sub-steps, positions, card kinds, and player actions. Encoding those as free-form strings or loosely typed records invites invalid combinations (“MainPhase” typos, actions that cannot exist in a phase, positions that monsters cannot hold) and pushes correctness into scattered runtime checks.

F# discriminated unions and nested types let the type system carry much of that structure. The codebase already uses this style widely, for example:

- `PlayerId`, `Position`, `Phase` (`BattlePhase of BattleStep`), `CardInfo`, `Event` on the Board side
- `PlayerPair<'T>` for per-player values (zones, life points): both players are always present, so a "missing player" error cannot occur
- `Action`, `DuelError`, `SetupError` on the Duel side

Feature text and public APIs use the same whole-word vocabulary (`NormalSummon`, `Main Phase 1`), which matches the DU case names rather than abbreviations.

## Decision

1. Model phases, actions, positions, card info, and similar closed domains as **discriminated unions** (and nested DUs where structure matters), not as stringly-typed tags.
2. Prefer making illegal combinations **unrepresentable** where practical (e.g. battle sub-structure under `BattlePhase of BattleStep`) over validating free strings after the fact.
3. Keep engine logic matching on those unions; do not introduce parallel string enums for the same concepts in production code.
4. Align public action/phase naming with whole words so Gherkin steps and API cases stay consistent (contributor naming conventions live with day-to-day rules, not as a separate architecture ADR).
5. Build a value with a structural invariant (a fixed size, a required shape) **once** through a validating constructor and check it again at its access functions, so the rest of the code never sees an invalid value. `ZoneRow<'T>` is the example: it is built from exactly five slots (`ZoneRow.ofList`) and its slot indices are checked at the access functions, so board code never handles a row of the wrong width.

Runtime `Result` / error DUs (`BoardError` in `YugiohBot.Board`, `DuelError`) remain for dynamic illegality (occupied zone, action not in `actions` list, etc.); this decision does not claim every rule is encoded in types.

## Numeric rules as value objects

A number that must be greater than zero (turn numbers, draw counts, life-point amounts) is a `Positive<'T>` from `YugiohBot.ValueObjects`. It is built once with `Positive.tryCreate`, which returns `Error (NotPositive actual)` for zero, negative or NaN input, so downstream code never re-checks the sign. Where zero meant "nothing happens", the producer emits no event instead of a zero-valued one.

## Consequences

- Exhaustive matches surface new phases/actions at compile time when unions grow.
- Call sites stay clearer (`EnterBattlePhase` vs a magic string).
- Some dynamic rules still need explicit checks and error cases; types narrow the space but do not replace the rules engine.
- Light enforcement is mainly code review and existing typed public surfaces in `.fsi` files; there is no ArchitectureTest that bans `string` phase names.
