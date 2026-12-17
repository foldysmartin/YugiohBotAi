# Expose library contracts via paired `.fsi` / `.fs`

## Status

Accepted (retrospective)

## Context

Cross-project APIs in F# can drift if “public” means whatever happens to be compiled as public in implementation files. This repo previously used convention files such as `*.Public.fs` / `PublicApi.fs`; those are easy to misuse and hard to keep as a minimal surface.

The compiler already supports signature files (`.fsi`): members not declared in the signature stay inaccessible to other files and projects. Pairing each public surface with a signature makes the published contract explicit and reviewable.

Libraries that need a stable cross-project surface: `YugiohBot.ValueObjects`, `Shuffle`, `Board`, `Duel`, `CardEffects`, `Cards`, `PlayerView`, `GameLoop`, `RandomPlayer`, `MctsPlayer`. Console and test projects do not publish that kind of contract.

## Decision

1. Each of the ten library projects exposes its cross-project surface only through **paired `.fsi` / `.fs` files**.
2. Layout: `{Name}Type.fsi`/`.fs` for type clusters; `{Module}.fsi`/`.fs` for public modules; unpaired `.fs` files must be `module internal` or `type internal` (`Program.fs` exempt).
3. Each `.fsi` appears **immediately before** its paired `.fs` in the `.fsproj`.
4. Export only what a downstream consumer needs; do not grow the signature for unused helpers.
5. Do not add `[<AutoOpen>]` to new public modules.
6. Do not add or keep legacy facade files (`PublicApi.fs`, `*.Public.fs`).
7. Downstream code and TickSpec steps consume the signature surface only — never `internal` modules. Test helpers stay in `tests/…`, not in production `.fsi` files.

XML documentation for public API lives on the `.fsi` side (see `.cursor/rules/xml-documentation.mdc`).

## Consequences

- The compiler and code review share one explicit contract per public module/type cluster.
- Internal implementation can change without widening the published surface.
- Adding a new public member requires an intentional `.fsi` edit (and usually a downstream consumer).
- Light enforcement: `YugiohBot.ArchitectureTests` (`SignatureFilesExist`, `FsiImplementationPairs`, `NonPublicFilesAreInternal`, `NoLegacyPublicApiFiles`) and `.cursor/rules/signature-files.mdc`.
- README and agent docs must describe `.fsi`/`.fs` pairs, not `*.Public.fs`.
