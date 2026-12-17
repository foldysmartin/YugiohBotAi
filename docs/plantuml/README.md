# Flow diagrams

How this repository draws its flows, and the rules a diagram must follow.

## What a flow diagram is

A PlantUML **sequence** diagram, one per user-facing flow, under [`flows/`](flows/). A reader opens
one file and can answer: which `src/*.fsproj` projects a flow touches, in what order, what each one
reads or produces, and which project owns the state it changes.

Every file starts with `@startuml <slug>` (the slug is the file name), then `title`, then
`autonumber`.

The diagrams are documentation of behaviour that already exists. They never describe planned work.

Phase-window detail (Draw, Main 1, Battle Start/Step/End, Damage Step, End) stays in
[`../duel/`](../duel/) as state diagrams. Flow diagrams point at those files; they do not repeat
them.

## Participants

- One `participant` per participating `src/*.fsproj`, named as the project
  (`"YugiohBot.Duel" as duel`). The entry point is a participant too: `YugiohBot.Console`, or
  `Program.main` for the demo flow.
- A flow draws only the projects it reaches.
- A diagram never draws a module, type, or function as its own participant. Module and function
  names (`Game.apply`, `ChainController`, `Board.apply`) appear in parentheses in labels.
- `YugiohBot.Board` is where mechanical events land, but it is a plain `participant`, not a
  `database`. There is no database, bus, or external system, so no `<<external>>` participants.
- Declare participants left to right, because in a sequence diagram declaration order is the layout.
  `YugiohBot.Console` and `YugiohBot.RandomPlayer` come first: the console is the host that starts
  the duel and the random player is a participant the host supplies. Then follow the dependency
  stack in [ADR 0005](../adr/0005-layered-project-dependencies.md): GameLoop, then Cards /
  CardEffects, then Duel, then Board / Shuffle.

Ownership the diagrams double as a map of:

| Project | Owns |
|---|---|
| `YugiohBot.Board` | `BoardState`, fixed-width `ZoneRow` zones and the `Event` fold (`Board.apply`, `BoardQueries`) |
| `YugiohBot.Shuffle` | Fisher–Yates deck order |
| `YugiohBot.Duel` | `DuelState` (`Board`, `RecentEvents` read oldest first via `Duel.eventHistory`, `PendingResolution` and its `Resume` continuations, `Chain`, `Effects`) |
| `YugiohBot.CardEffects` | card behaviour hooks (`canActivate`, `triggerEffect`, `continuousEffect`, …) |
| `YugiohBot.Cards` | card catalog and deck build |
| `YugiohBot.GameLoop` | the `Player` type and the turn loop (`runDuel`) |
| `YugiohBot.RandomPlayer` | a random legal-action `Player` |
| `YugiohBot.MctsPlayer` | seated agents, the match loop (`runMatch`) and the search agent (`createAgent`) |

## Focus

Each diagram has one **focus** participant. It draws only the focus's direct calls, one level deep.
What a called project does in turn belongs to that project's own diagram and is replaced by a
pointer note.

| Flow | Focus | Entry point | Direct calls drawn | Pointer note to |
|---|---|---|---|---|
| `standard-duel` | `YugiohBot.GameLoop` | `YugiohBot.Console` | `Duel` (actions, apply), the console player, `RandomPlayer` | `apply-action` |
| `build-deck` | `YugiohBot.Cards` | `YugiohBot.Console` | `Shuffle`, `CardEffects` | none |
| `create-duel` | `YugiohBot.Duel` | `YugiohBot.Console` | `Shuffle`, `Board` | `../duel/draw.puml` |
| `apply-action` | `YugiohBot.Duel` | `YugiohBot.Console` | `Board` | `activate-and-chain`, `../duel/main1.puml`, `../duel/main2.puml` |
| `activate-and-chain` | `YugiohBot.Duel` | `YugiohBot.Console` | `Board` | `../duel/` |
| `attack-and-damage` | `YugiohBot.Duel` | `YugiohBot.Console` | `Board` | `../duel/battle-step.puml`, `../duel/damage-step.puml` |
| `ai-match` | `YugiohBot.MctsPlayer` | `YugiohBot.Console` (`mcts-match`, `benchmark`) | `Duel` (createGame, actions, apply), `PlayerView`, `Shuffle` | `apply-action` |
| `practice-demo` | `YugiohBot.Console` (demo setup) | `Program.main` | `Cards`, `Board`, `Duel`, `GameLoop` | `standard-duel` for the loop |

- Do not duplicate content between diagrams. Point at the diagram that owns it.
- Entry points are `==` sections or `alt`/`else` branches, never separate files. A flow with two
  ways in (the human and the random player in `standard-duel`) draws the loop once.
- A step shared by several entry points is drawn once.

## Labels and actions

- Arrow labels are descriptive sentences, with the code name in parentheses where it helps find the
  code: `Declare the attack (Game.resolveAttack)`. A hop into `YugiohBot.Board` names the events it
  folds.
- No phase-window shorthand (`D1`/`D2`, `BB1`–`BB3`, `BDS1`/`BDS2`, `M1`–`M4`, `Ep1`–`Ep3`). That is
  the vocabulary of [`../duel/`](../duel/). Spell the window out: the phase, the acting player, and
  whether it is a fast window or a checkpoint.
- Use a return arrow (`-->`) only when what comes back matters to the next step, for example
  `Ok DuelState | Error DuelError` or `Ok Card list | Error DeckError`.
- A `Pass` that moves control from one participant to another is drawn as its own arrow, never
  folded into the window it opens.

## What a flow diagram leaves to notes

- The happy path is the diagram. Use `alt`/`else` only where the flow really takes two paths.
- Failures go in a `note` on the participant that owns the work, naming the `DuelError` /
  `SetupError` / `DeckError` case and what the caller does with it. A `failwith` path says so; it is
  not one of those cases.
- A shortcut that skips steps (a turn-1 draw skip, an empty fast window auto-skipping, a `GameOver`
  stop) is a note beside the step it skips.
- A note points to the owning diagram, or to `../duel/<phase>.puml`, where behaviour continues
  elsewhere.

## When to change a diagram

| Code change | Diagram change |
|---|---|
| New action case in `Duel.apply` | extend the owning flow (`apply-action`, `activate-and-chain`, or `attack-and-damage`) |
| New demo module in `YugiohBot.Console` | extend `practice-demo` |
| New `.fsproj` called by a flow's focus | add that call, one level deep, to that flow only |
| Route, demo, or module removed | reduce, then delete the file and its SVG together |
| Label or function name renamed | edit the label; keep the steps |

## Rendering

[`render.sh`](render.sh) renders every `flows/*.puml` into `svg/<slug>.svg`. Run it after editing a
diagram and commit the regenerated SVG with the source.

The script uses PlantUML's built-in Smetana layout, so no Graphviz install is needed and rendering
is offline. It requires `plantuml` on `PATH`; the dev container provides it, so rebuild the
container if the command is missing.

## Source of truth per flow

| Flow | Focus | Re-read to check for drift |
|---|---|---|
| `standard-duel` | `GameLoop` | `Program.runStandardDuel`, `GameLoop.runDuel`, `PlayerView.project`, `ConsolePlayer.create`, `RandomPlayer.create` |
| `build-deck` | `Cards` | `Program.buildDeck`, `Cards.buildRandom`, `CardsLogic.validateEntries`, `Shuffle.shuffle` |
| `create-duel` | `Duel` | `Duel.createGame`, `Game.createGame`, `Game.advanceThroughDrawPhase`, `ChainController.enterD1` |
| `apply-action` | `Duel` | `Duel.apply`, `Game.apply`, `SummonPipeline.declareNormalSummon`/`declareSpecialSummon`, `ZoneSelection` |
| `activate-and-chain` | `Duel` | `Game.applyActivate`, `ChainController.afterChainLinkDeclared`/`resolveLIFO`/`handlePass`, `EventResolver` |
| `attack-and-damage` | `Duel` | `Game.resolveAttack`, `ChainController.enterBb2`, `BattlePipeline.runDamageTimingPipeline` |
| `ai-match` | `MctsPlayer` | `Program.runMctsMatch`, `BenchmarkMode.run`, `MctsPlayer.runMatch`, `MctsPlayer.createAgent`, `MctsSearch.decide`, `MctsWorld.sampleWorld`, `Duel.createGame`, `Duel.answeringPlayer`, `PlayerView.project` |
| `practice-demo` | `Console` | `Program.main` demo subcommand, `DemoCommon.freshMainPhase1State`/`runDemoWithOpponent`, `Duel.createOnGoingGame` |

The right-hand column names functions for drift-checking. Those names never appear as participants
in a diagram; they belong to the project in the focus column.
