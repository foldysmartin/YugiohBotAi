# Architecture Decision Records

Canonical architecture decisions for YugiohBot live here. Day-to-day contributor and agent rules remain in `.cursor/rules/` and the slim `AGENTS.md`.

| ADR | Title |
|-----|--------|
| [0001](0001-board-mechanical-vs-duel-orchestration.md) | Separate mechanical Board from Duel orchestration |
| [0002](0002-fsi-signature-contracts.md) | Expose library contracts via paired `.fsi` / `.fs` |
| [0003](0003-bdd-tickspec-via-duel-api.md) | Behavioural tests are TickSpec scenarios through the Duel API |
| [0004](0004-no-module-level-mutable-orchestration.md) | No module-level mutable duel orchestration |
| [0005](0005-layered-project-dependencies.md) | Enforce a one-way layered project dependency graph |
| [0006](0006-parse-dont-validate.md) | Prefer discriminated unions so invalid states are hard to represent |
| [0007](0007-architecture-tests-as-enforcement.md) | Encode architectural invariants as ArchitectureTests |
| [0008](0008-state-parametric-continuations.md) | Paused resolutions resume from the state they are given |
| [0009](0009-redacted-player-view.md) | Players observe a redacted view, never the duel state |

Timing diagrams (not ADRs): [`docs/duel/`](../duel/).

Plans (not ADRs): [Phase 2 — learned evaluator](../ai/phase-2-learned-evaluator.md).
