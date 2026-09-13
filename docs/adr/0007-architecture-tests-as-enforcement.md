# Encode architectural invariants as ArchitectureTests

## Status

Accepted (retrospective)

## Context

Several architecture decisions in this set are easy to violate accidentally (public-surface layout, purity boundaries, how tests may touch the board, and similar structural rules). Cursor rules and contributor docs state the intent, but prose alone does not fail CI.

The solution includes `tests/YugiohBot.ArchitectureTests`: an xUnit project that inspects source layout and related structural constraints. It is separate from behavioural TickSpec coverage and does not exist to encode individual card or phase rules.

## Decision

1. Treat **ArchitectureTests** as the automated enforcement layer for structural and boundary invariants that ADRs and `.cursor/rules` describe.
2. Keep ArchitectureTests separate from `YugiohBot.Tests`: structural checks only — no duel scenarios.
3. When a new architectural rule is worth blocking merges, add or extend an ArchitectureTest rather than relying only on prose.
4. Do not use ArchitectureTests to encode game rules; those remain TickSpec features (ADR 0003).
5. Document the *role* of ArchitectureTests here; keep the concrete checklist of assertions in the test project (and rules that point at it), not frozen in this ADR.

## Consequences

- CI can reject structural regressions without depending on every review catching them.
- Not every architectural preference needs a scanner on day one; gaps can stay under review until a test is worth adding.
- Contributors should expect `dotnet test` (including ArchitectureTests) to matter when changing project layout, public surfaces, or test boundaries.
- This ADR stays stable as new checks are added; readers look at `YugiohBot.ArchitectureTests` for the current set of assertions.
- Day-to-day narrative remains paired with `.cursor/rules`, which can name specific checks without dating this decision record.
