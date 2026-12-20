# Phase 2 — Learned evaluator (plan)

Status: plan, not implemented. It extends the Phase 1 search agent (`MctsPlayer.createAgent`), which is
described in the [README](../../README.md#search-agent) and drawn in
[`ai-match`](../plantuml/flows/ai-match.puml).

## Goal

Replace the hand-written leaf heuristic with a learned **value head** and add a learned **policy head**
that guides selection, AlphaZero-style. MCTS stays: world sampling, the per-world tree, negamax backup,
the parallel worlds and the visit-count merge are kept as they are. Only the two scoring points below
change.

## Insertion points

| Today (Phase 1) | Phase 2 |
|---|---|
| Leaf score: `MctsPlayerInternal.evaluate seat (PlayerView.project seat leaf)`, a float in [-1, 1]: a tanh-squashed weighted sum of life points, face-up attack, cards and normal-summon availability. The public `MctsPlayer.evaluate` wraps the same value as an opaque `Reward`, its only construction point. | A value head over the same `PlayerState` returns a float, clamped once to [-1, 1] inside `MctsPlayerInternal.evaluate`, so everything downstream, including the negation in the backup and the `Reward` wrapping in `MctsPlayer.evaluate`, is unchanged. Terminal leaves keep `WinScore`/`LossScore`. |
| Selection: UCB1, `mean + 1.41 · sqrt(ln N_parent / n_child)`, unvisited children expanded first in legal order. | PUCT: `mean + c_puct · P(a) · sqrt(N_parent) / (1 + n_child)`, where `P` is the policy head's distribution over the node's legal actions. With a prior, children no longer have to be expanded in legal order before any is revisited. |
| Playout: uniform random to game over or 60 plies. | Dropped or shortened: the value head scores the expanded node directly. A short random playout can be kept as an ablation. |

The public surface does not change: `createAgent` still takes a `SimulationConfig` and returns an
`Agent`. A model path (or loaded session) becomes part of the agent's configuration, added as a new
field or a second constructor when the work starts.

## Inference

ONNX Runtime from F#, loaded inside `YugiohBot.MctsPlayer`. Production code stays F#; no Python process
at runtime. One inference session is shared read-only by the parallel worlds (ONNX Runtime sessions are
thread-safe for `Run`). Batching leaf evaluations across worlds is an optimisation for later.

## Training

Python and PyTorch, in a directory outside `src/` (for example `training/`), exporting ONNX. Nothing in
`src/` depends on Python. Training data comes from files the F# side writes.

## Data

Self-play through `MctsPlayer.runMatch` with search agents in both seats. For every decision record:

- the `PlayerState` the agent observed, encoded (see below);
- the legal actions, in engine order;
- the root visit distribution after the merge (the policy target);
- the final outcome from the deciding player's perspective (the value target).

`PlayerState` has structural equality, which supports de-duplication of positions. Card ids are fresh
`Guid`s per deck build, so de-duplication across games must compare an encoding that uses card identity
(name and stats), not `CardId`.

## Encoding

- **Cards:** static features (type, level, attribute, race, ATK/DEF) plus a learned embedding per card
  name that stands in for its effect text.
- **Board:** fixed-shape tensors per side — five monster slots, five spell/trap slots, field zone, hand
  (own: cards; opponent: count plus visible cards), graveyard, deck counts, life points, phase, turn.
  `ZoneRow` already gives the fixed five-slot layout.
- **History:** the observed `PlayerEvent` history, oldest first, as a sequence input (most recent N
  events), since some information exists only in the history.
- **Actions:** each legal action is encoded against the board (action kind plus the card or slot it
  refers to), so the policy head scores a variable-length legal list.

## Belief model

Phase 1 samples hidden cards from the opponent's real remaining cards (belief model B): the opponent's
unseen hand cards and deck are reshuffled together, cards visible to the agent stay in hand. The search
therefore knows which cards the opponent has left, though not where. Self-play data inherits that bias,
and benchmark win rates overstate fair-play strength; quote them with this caveat. A learned belief
model (predicting the opponent's hidden cards from the observation and history) would remove it and is a
candidate Phase 3 item. Known-but-not-visible hand cards (returned from the field) are still not tracked.

## Deferred from Phase 1: transposition table

Phase 1 uses a plain tree per world. If repeated positions turn out to be frequent, add a table keyed by
`(BoardState, AnsweringPlayer, PendingKind, legal actions)` where
`PendingKind = NoPending | CardInput of sourceCardId | FastWindow of WindowKind`. With a value head the
table also caches evaluations, which matters more than in Phase 1 because inference is the dominant cost.

## Risks

- **Hidden information:** the value head learns from determinised self-play and may exploit belief-model
  knowledge it will not have against a real opponent.
- **Action-space growth:** more cards and windows widen the legal list; the policy head must handle
  variable-length actions, and PUCT with a weak prior can explore worse than UCB1.
- **Training cost:** self-play is slow. The Phase 1 engine costs roughly 0.2 ms per applied action in a
  Debug build, and a default-budget decision (1000 iterations × 4 worlds) took about 5 s on a 12-core
  Debug run; data generation needs smaller budgets, Release builds, or batching.
- **Reproducibility:** search is deterministic per seed, but training is not bit-for-bit reproducible on
  GPUs; pin model files by hash and record the seed and budget with every benchmark.
- **Model/engine drift:** a card or engine change can invalidate a trained model silently; version the
  encoding and check it at load time.
