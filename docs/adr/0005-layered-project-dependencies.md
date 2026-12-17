# Enforce a one-way layered project dependency graph

## Status

Accepted (retrospective)

## Context

The solution has several libraries (mechanical board, duel orchestration, card construction, card catalog, game loop, bots, console) plus behavioural and architecture tests. Without a clear dependency direction, lower layers start referencing higher ones (e.g. Board knowing about effects, or Duel depending on the card catalog), which collapses the Board/Duel split and makes builds and refactors brittle.

The current `.fsproj` references already form a layered DAG. Ownership is roughly:

- **ValueObjects** — numeric/domain value objects (`Positive<'T>`); the lowest layer, no project references.
- **Board** — pure mechanical state (`BoardState`, events, queries); references ValueObjects.
- **Shuffle** — deck shuffle utility; no project references.
- **Duel** — orchestration and public duel API; references Board and Shuffle.
- **CardEffects** — card construction helpers (`Spell`, `Monster`, targeting/filters); references Duel and Board.
- **Cards** — catalog and deck build; references CardEffects, Duel, Shuffle.
- **PlayerView** — redacted observation of a duel for one player (`PlayerState`, `PlayerView.project`); references Duel and Board.
- **GameLoop** — turn loop and the `Player` contract (`PlayerState -> Action list -> Action`); references Duel and PlayerView.
- **RandomPlayer** — random legal-action player; references GameLoop.
- **MctsPlayer** — the search agent `MctsPlayer.createAgent`, the leaf heuristic `MctsPlayer.evaluate` and the match harness `MctsPlayer.runMatch`; references Duel, PlayerView, Shuffle (no GameLoop, no Cards).
- **Console** — host app; references Cards, Duel, PlayerView, GameLoop, RandomPlayer.
- **Tests** — TickSpec / properties; reference ValueObjects, Duel, CardEffects, Cards, PlayerView, GameLoop, RandomPlayer, MctsPlayer (not Board for mutation; queries allowed via referenced packages transitively as needed).
- **ArchitectureTests** — structural checks over source layout; no production project references.

## Decision

1. Dependencies may only point **down** the stack (toward Board/Shuffle), never up.
2. Use this allowed direction (a project may reference projects above it in this list):

```text
YugiohBot.ValueObjects
YugiohBot.Shuffle
YugiohBot.Board → ValueObjects
YugiohBot.Duel → Board, Shuffle, ValueObjects
YugiohBot.CardEffects → Duel, Board
YugiohBot.Cards → CardEffects, Duel, Board, Shuffle
YugiohBot.PlayerView → Duel, Board
YugiohBot.GameLoop → Duel, PlayerView
YugiohBot.RandomPlayer → GameLoop
YugiohBot.MctsPlayer → Duel, PlayerView, Shuffle
YugiohBot.Console → Duel, PlayerView, GameLoop, RandomPlayer, Cards
YugiohBot.Tests → ValueObjects, Duel, CardEffects, Cards, PlayerView, GameLoop, RandomPlayer, MctsPlayer
```

3. Keep ValueObjects free of any project reference, and Board free of Duel/CardEffects/Cards references so mechanical apply stays independent of orchestration and card catalog.
   Keep PlayerView free of GameLoop and Cards references: it observes duel state and knows nothing of who consumes the observation.
4. Put card *definitions* in Cards and card *construction/effect wiring helpers* in CardEffects; do not invert that (catalog must not become a dependency of Duel).

## Consequences

- New features must land in the correct layer; “quick” upward references are out of bounds.
- Console and tests compose higher-level projects rather than reimplementing engine rules.
- Direct `ProjectReference` edges are the living graph; reviewers should reject cycles or upward edges.
- There is **no** dedicated ArchitectureTest today that asserts the full DAG; layering is maintained by project files and contributor docs. Broader structural enforcement is covered in ADR 0007 for other invariants.
- Refreshing the README Projects table should match this stack.
