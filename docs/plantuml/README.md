# Flow diagrams

How this repository draws its flows, and the rules a diagram must follow.

## What a flow diagram is

A C4 **dynamic** diagram, one per user-facing flow, under [`flows/`](flows/). A reader opens one
file and can answer: which `src/*.fsproj` projects a flow touches, in what order, what each one
reads or produces, and which project owns the state it changes.

The diagrams are documentation of behaviour that already exists. They never describe planned work.

Phase-window detail (Draw, Main 1, Battle Start/Step/End, Damage Step, End) stays in
[`../duel/`](../duel/) as state diagrams. Flow diagrams point at those files; they do not repeat
them.

## Containers

- One `Container` per participating `src/*.fsproj`, and nothing deeper. A diagram never draws a
  module, type, or function as its own node — module names belong in a container's description
  column and in the `Rel` labels. If a flow needs to distinguish `Game.apply` from
  `ChainController`, that is an edge label, not a new box.
- A flow draws only the projects it reaches.
- Containers are flat. There are no `Container_Boundary` groups: boundaries are a C4 deployment
  concept, and drawing them here added a level of nesting the project graph does not have.
- `YugiohBot.Board` is where mechanical events land, but it is still an ordinary `Container`; it is
  not a `ContainerDb`. The event list a hop hands to `Board.apply` is the closest thing this
  repository has to a write, and its `techn` is `event fold`.
- There is no database, bus, or external system. Nothing here is a `System_Ext`.

## Ordering

- `YugiohBot.Console` and `YugiohBot.RandomPlayer` are drawn at the **top** of the diagram, above
  `YugiohBot.GameLoop`. The console is the host that starts the duel; the random player is a
  participant the host supplies. Neither is a layer the caller sits on.
- Below them, order follows the dependency stack in [ADR 0005](../adr/0005-layered-project-dependencies.md):
  GameLoop, then Cards / CardEffects, then Duel, then Board / Shuffle.
- Smetana ranks by edge direction, not declaration order, and ignores `-[hidden]-` links. When a hop
  must be drawn with a callee above its caller, use `Rel_Up(source, target, …)` / `Rel_Down(…)`
  rather than swapping the arguments — the arrow is identical, but the arguments keep naming the
  real direction of the call.

Ownership the diagrams double as a map of:

| Project | Owns |
|---|---|
| `YugiohBot.Board` | `BoardState` and the `Event` fold (`Board.apply`, `BoardQueries`) |
| `YugiohBot.Shuffle` | Fisher–Yates deck order |
| `YugiohBot.Duel` | `DuelState` (`Board`, `EventHistory`, `PendingResolution`, `Chain`, `Effects`) |
| `YugiohBot.CardEffects` | card behaviour hooks (`canActivate`, `triggerEffect`, `continuousEffect`, …) |
| `YugiohBot.Cards` | card catalog and deck build |
| `YugiohBot.GameLoop` | the `Player` type and the turn loop (`runDuel`) |
| `YugiohBot.RandomPlayer` | a random legal-action `Player` |

## Relationships

- `Rel(source, target, "n label", "techn")`.
- `n` numbers the step. When a file holds more than one scenario, the number restarts at 1 per
  scenario and carries a scenario letter (`1a`, `2a`, `1b`, …).
- `label` names the call or the state effect. A hop into `YugiohBot.Board` names the events it
  folds.
- `techn` is exactly one of `in-process`, `event fold`. Use `in-process` for calls and decisions
  inside the duel layer; use `event fold` only for the hop that hands `Event`s to `Board.apply`.
- Window shorthand (`D1`/`D2`, `BB1`–`BB3`, `BDS1`/`BDS2`, `M1`–`M4`, `Ep1`–`Ep3`) is the
  vocabulary of [`../duel/`](../duel/). A flow that uses it spells each term out in a note that names
  the phase, the acting player, and whether it is a fast window or a checkpoint.

## What a dynamic diagram cannot say

- No decisions and no stop terminals. The happy path is the diagram.
- Failures go in a `note` on the step that owns the work, naming the `DuelError` / `SetupError` /
  `DeckError` case and what the caller does with it.
- A shortcut that skips hops (for example a turn-1 draw skip, or an empty fast window auto-skipping)
  is a note, not a second edge.
- Every hop leaves a container the reader can name. A `Pass` that moves control from one participant
  to another is drawn as its own edge, never folded into the window it opens.

## When to change a diagram

| Code change | Diagram change |
|---|---|
| New action case in `Duel.apply` | extend the owning flow (`apply-action`, `activate-and-chain`, or `attack-and-damage`) |
| New demo module in `YugiohBot.Console` | extend `practice-demo` |
| New `.fsproj` referenced by a flow | a new container in that flow only |
| Route, demo, or module removed | reduce, then delete the file and its SVG together |
| Label or function name renamed | edit the label; keep the hops |

## Rendering

[`render.sh`](render.sh) renders every `flows/*.puml` into `svg/<slug>.svg`. Run it after editing a
diagram and commit the regenerated SVG with the source.

The script uses PlantUML's built-in Smetana layout, so no Graphviz install is needed. The C4 stdlib
ships inside the PlantUML jar, so rendering is offline. It uses `plantuml` when it is on `PATH`, and
otherwise falls back to `PLANTUML_JAR`.

## Source of truth per flow

| Flow | Re-read to check for drift |
|---|---|
| `standard-duel` | `Program.runStandardDuel`, `GameLoop.runDuel`, `ConsolePlayer.create`, `RandomPlayer.createWithLogger` |
| `build-deck` | `Program.buildDeck`, `Cards.buildRandom`, `CardsLogic.validateEntries`, `Shuffle.shuffle` |
| `create-duel` | `Duel.createGame`, `Game.createGame`, `Game.advanceThroughDrawPhase`, `ChainController.enterD1` |
| `apply-action` | `Duel.apply`, `Game.apply`, `SummonPipeline.declareNormalSummon`/`declareSpecialSummon`, `ZoneSelection` |
| `activate-and-chain` | `Game.applyActivate`, `ChainController.afterChainLinkDeclared`/`resolveLIFO`/`handlePass`, `EventResolver` |
| `attack-and-damage` | `Game.resolveAttack`, `ChainController.enterBb2`, `BattlePipeline.runDamageTimingPipeline` |
| `practice-demo` | `Program.main` demo flags, `DemoCommon.freshMainPhase1State`/`runDemoWithOpponent`, `Duel.createOnGoingGame` |

The right-hand column names functions for drift-checking. Those names never appear as nodes in a
diagram — they belong to the project in the left-hand column.
