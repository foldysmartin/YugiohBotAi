# YugiohBot — Agent & Contributor Rules

## Architecture

Canonical architecture decisions live in [`docs/adr/`](docs/adr/README.md). Prefer those ADRs over restating layering, purity, signatures, or testing model here.

Phase-window behaviour is drawn in [`docs/duel/`](docs/duel/); user-facing flows are C4 dynamic diagrams in [`docs/plantuml/`](docs/plantuml/README.md). Re-render with `docs/plantuml/render.sh` after editing a flow.

## Day-to-day rules

Follow always-applied Cursor rules under [`.cursor/rules/`](.cursor/rules/), including signature files, XML documentation, compiler settings, Board/Duel purity, BDD tests, and contributor conventions (naming, debugging scripts).

## Stack

- F# for all production code
- TickSpec for all behavioural tests (`YugiohBot.Tests`)

## Tooling (Windows / PowerShell)

PowerShell does not reliably support `&&` as a command separator across environments. Prefer:

- Separate commands (recommended), or
- `;` to run sequential commands in one invocation, or
- `cmd /c "a && b && c"` when you explicitly need cmd-style chaining.

Example (PowerShell-friendly git triage):

```powershell
git status
git diff --stat
git diff --cached --stat
git log -5 --oneline
```

## Git commits

- Use an imperative, present-tense subject line (≤ 72 chars) that describes the change at a high level.
- Add a short body describing the behavioural impact and how it was tested.

Template:

```text
<Imperative subject>

<1–3 sentences explaining why/behaviour changed.>
<Tests: dotnet test / relevant feature names.>
```
