# YugiohBot — Agent & Contributor Rules

## Stack

- F# for all production code
- TickSpec for all behavioural tests (`YugiohBot.Tests`)

## Module boundaries

- Each library project exposes its cross-project contract through **`.fsi` signature files** paired with **`.fs` implementations** (see `.cursor/rules/signature-files.mdc`; enforced by `YugiohBot.ArchitectureTests`)
- Related rules: `xml-documentation.mdc`, `compiler-settings.mdc`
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

- Card construction and effects live in `YugiohBot.CardEffects` via `Spell`, `Monster`, `Targeting`, and `Filters`; card catalog wiring is in `YugiohBot.Cards` (`SpellDefinitions`, `MonsterDefinitions`, `CardsLogic`).

### Architecture tests (`YugiohBot.ArchitectureTests`)

- **Signature files** — `SignatureFilesExist`, `FsiImplementationPairs`.
- **Internal-only files** — `NonPublicFilesAreInternal` (exempts paired `.fs`, `Program.fs`).
- **Legacy forbidden** — `NoLegacyPublicApiFiles`.
- **No module-level mutable** — `NoModuleLevelMutable under src libraries`.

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
- Use `StepDefinitions/StepHelpers.fs` to build Given-state; do not duplicate game logic in test code
- Register new feature files in `TickSpecDiscovery.fs` and `YugiohBot.Tests.fsproj`
- Tests should be written in domain language rather than technical language
- Step bindings are the only non-feature test code (plus `StepHelpers.fs`)
- TickSpec remains the primary behavioural spec. **Engine invariants** may additionally live in `tests/YugiohBot.Tests/Property/*.fs` using FsCheck; these assert cross-cutting properties, not individual game rules.

## Debugging

- When TickSpec tests fail, use **`*.fsx` scripts** to interactively probe the public API — load state, call `Duel.createGame` / `Duel.actions` / `Duel.apply`, inspect results
- Place scripts under `temp/`; they are not compiled into any project
- Keep scripts focused: one scenario per file, no stale experiments

## Tooling (Windows / PowerShell)

- PowerShell does not reliably support `&&` as a command separator across environments. Prefer:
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

## Do not

- Add xUnit/NUnit modules with `[<Fact>]` or `[<Theory>]` that assert engine behaviour (`TickSpecDiscovery.fs` uses xUnit only as the scenario runner; `Property/*.fs` uses FsCheck property tests for cross-cutting invariants only; `YugiohBot.ArchitectureTests` enforces module-boundary structure)
- Add or keep legacy facade files (`Duel.fs`, `CardData.fs`, `CardEffects.fs`, public `Types.fs`) or convention files (`*.Public.fs`, `PublicApi.fs`) — use `.fsi`/`.fs` pairs instead
- No module-level mutable duel orchestration in `src/` (enforced by ArchitectureTests)
