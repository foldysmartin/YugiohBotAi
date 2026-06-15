# YugiohBot

Phase 1 F# Yu-Gi-Oh duel engine: game setup, Standby/Draw phase flow, illegal-action rejection, and deck-out endgame.

Full rules, public API, and mandatory test scenarios are defined in [spec.md](spec.md).

## Projects

| Project | Role |
|---------|------|
| `YugiohBot.Duel` | Core game types and logic (`createGame`, `actions`, `apply`) |
| `YugiohBot.CardData` | Card construction (`monsterCard`) |
| `YugiohBot.Tests` | xUnit unit tests and TickSpec BDD scenarios |

Public API is exposed only through `YugiohBot.Duel/Duel.fs` and `YugiohBot.CardData/CardData.fs`. All other modules are internal.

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

Tests include:

- **xUnit** — focused tests for `actions`, `apply`, and facade coverage
- **TickSpec** — Gherkin scenarios in `tests/YugiohBot.Tests/Features/` (GameSetup, StandbyPhase, DrawPhase, DeckOut)

## Solution layout

```text
YugiohBot.sln
src/
  YugiohBot.Duel/       # Types.fs, Game.fs (internal), Duel.fs (public)
  YugiohBot.CardData/   # Cards.fs (internal), CardData.fs (public)
tests/
  YugiohBot.Tests/      # Features/, StepDefinitions/, unit tests
```
