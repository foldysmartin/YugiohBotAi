# YugiohBot — Agent & Contributor Rules

## Stack

- F# for all production code
- TickSpec for all behavioural tests (`YugiohBot.Tests`)

## Module boundaries

- Each project has one concern; its published contract lives in `*.Public.fs` files
- Implementation modules are `internal`; downstream projects consume only `*.Public.fs` surfaces
- Dependency direction (each project may only reference projects above it in this list):

```text
YugiohBot.Shuffle
YugiohBot.Duel → Shuffle
YugiohBot.CardEffects → Duel
YugiohBot.Cards → CardEffects, Duel, Shuffle
YugiohBot.GameLoop → Duel
YugiohBot.RandomPlayer → GameLoop
YugiohBot.Console → Duel, GameLoop, RandomPlayer, Cards
YugiohBot.Tests → Duel, CardEffects, Cards, GameLoop, RandomPlayer
```

- Do not add project references that violate this graph

### Published contract (`*.Public.fs`)

Each library project exposes its cross-project surface through one or more files named **`*.Public.fs`** (e.g. `Duel.Public.fs`, `CardEffects.Public.fs`). The `Public` suffix marks a file as part of the published contract.

**File layout (per project):**

- **`*.Public.fs`** — public types and thin forwarding modules only; no business logic, catalogs, or algorithms
- **`*.Facade.Public.fs`** (when needed) — one-line forwards to internal modules; compile after implementation files
- **Internal `*.fs` files** — e.g. `Game.fs`, `CardsData.fs`, `SpellBuilder.fs`; all `module internal`; hold all implementation
- Compile order in the `.fsproj` is not prescribed; list files in whatever order satisfies F# forward references

**What belongs in `*.Public.fs`:**

- Discriminated unions, records, and other types downstream projects need
- One-line forwards from a public module to an internal implementation (e.g. `let apply = Game.apply`)
- Trivial accessors on public types defined in the same file (e.g. `CardDefinition.key`)

**What does not belong in `*.Public.fs`:**

- Game rules, card effects, deck building, loops, or any other business logic
- Data catalogs (card pools, spell definitions wired to builders)
- `internal` implementation modules nested inside a public file — use a separate internal `*.fs` file instead

**Surface size:**

- Export only what at least one downstream project (`Tests`, another library) actually uses
- Add to `*.Public.fs` on demand when wiring a dependency; remove unused exports
- Do not expose helpers unless a consumer needs them

**Canonical types:**

- Types downstream projects need are defined once in the appropriate `*.Public.fs` file
- Internal-only types live in `internal` modules — never duplicated in public files

**Example (`YugiohBot.Duel`):**

```fsharp
// Duel.Public.fs — types only
namespace YugiohBot.Duel
type Phase = DrawPhase | MainPhase1 | ...
type GameAction = NormalSummon of ... | EnterEndPhase | ...
type GameState = { ... }
```

```fsharp
// Duel.Facade.Public.fs — thin forwards only
[<AutoOpen>]
module Duel =
 let createGame = Game.createGame
 let actions = Game.actions
 let apply = Game.apply
```

```fsharp
// Game.fs — internal
module internal Game = ...
```

## Parse, don't validate

- Use discriminated unions for phases, actions, positions, and card info
- No stringly-typed phase or action names in engine logic
- Invalid game states must be unrepresentable where practical

## Naming

- Use whole words in type names, discriminated-union cases, and record fields — no abbreviations
- Prefer `NormalSummon` over `NormSum`; `EnterBattlePhase` over `EnterBP`; `FaceUpAttack` over `FA`
- Feature scenarios and step-binding text should use the same full-word names as the public API (`Main Phase 1`, `NormalSummon`, not shorthand)

## Testing

- All behavioural tests are TickSpec `.feature` files in `tests/YugiohBot.Tests/Features/`
- TickSpec step bindings call library projects only via each project's `*.Public.fs` surfaces
- Use `StepDefinitions/StepHelpers.fs` to build Given-state; do not duplicate game logic in test code
- Register new feature files in `TickSpecDiscovery.fs` and `YugiohBot.Tests.fsproj`
- Tests should be written in domain language rather than technical language
- Step bindings are the only non-feature test code (plus `StepHelpers.fs`)
- TickSpec remains the primary behavioural spec. **Engine invariants** may additionally live in `tests/YugiohBot.Tests/Property/*.fs` using FsCheck; these assert cross-cutting properties, not individual game rules.

## Debugging

- When TickSpec tests fail, use **`*.fsx` scripts** to interactively probe the public API — load state, call `createGame` / `actions` / `apply`, inspect results
- Place scripts under `temp/`; they are not compiled into any project
- Keep scripts focused: one scenario per file, no stale experiments

## Do not

- Add xUnit/NUnit modules with `[<Fact>]` or `[<Theory>]` that assert engine behaviour (`TickSpecDiscovery.fs` uses xUnit only as the scenario runner; `Property/*.fs` uses FsCheck property tests for cross-cutting invariants only)
- Call `internal` modules from step bindings or helpers
- Add test-only helpers to production `*.Public.fs` files — keep them in `StepDefinitions/`
- Add or keep legacy facade files (`Duel.fs`, `CardData.fs`, public `Types.fs`) — use `*.Public.fs` instead
- Add public types or functions outside `*.Public.fs` files
