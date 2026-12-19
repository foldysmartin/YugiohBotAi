# Paused resolutions resume from the state they are given

## Status

Accepted

## Context

When an effect needs a player choice (a target, a zone, the order of looked cards), the engine stores a
`PendingResolution.CardInput` on the duel state and waits for the next `Duel.apply`. The continuation
inside it used to close over the `GameState` that existed when the effect paused, and resolved the
choice against that saved copy.

That is correct only while nothing outside the engine changes the state between pause and resume. The
planned search agent (Phase 1 MCTS) does exactly that: before searching a decision it samples a world,
replacing the hidden parts of the state (hand and deck contents and order) while keeping card ids. A
continuation that resolves against its saved copy would silently undo the sample, and a reorder would
use a deck order that no longer exists.

`FastActionWindow` continuations (`afterChain`, `onPassClose`) already received the state as an
argument; `CardInput` was the odd one out.

The two pending kinds were still applied differently. `Duel.apply` resumed a `CardInput` by calling
its continuation with the chosen action, but answered a `FastActionWindow` by matching the action
itself: Pass ran `onPassClose`, and Activate went through the same activation code as a Main Phase
Activate, outside the window. A caller had to know which kind was pending to know how a choice is
resolved.

## Decision

1. Every `PendingResolution` continuation takes the state to resume from as an argument. None reads a
   state captured when the pause was created.
2. The pause site sets `GameState.AnsweringPlayer` before pausing; continuations leave it unchanged, so
   resuming from a supplied state cannot re-apply an owner override taken from a stale copy.
3. `FastActionWindow` carries a per-choice continuation of the same shape as `CardInput`'s
   (`GameState -> Action -> Result<GameState, DuelError>`). It resolves Pass (yield priority: the
   next window, the chain resolve, or the phase step) and Activate (add a chain link). `Duel.apply`
   treats both pending kinds the same way: check the action is one of the choices, then call the
   continuation with the current state. The `onPassClose` field is gone; it lives inside the
   continuation. Only the follow-up differs: a `CardInput` choice can leave an unpaused chain, which
   `Duel.apply` then resolves, while a window continuation already ends in a new window, a resolved
   chain, or the next phase step.
4. `afterChain` stays a field of `FastActionWindow`. The Activate continuation runs the activation
   against the supplied state, which still holds the window, and the new chain link reads
   `afterChain` from it. That read also happens when a trigger declares the link while the
   activation's events are folded (`EventResolver.finishDeclaredChain`), deep inside the fold, where
   passing `afterChain` down would mean threading it through every fold call.
5. Card-level `AwaitingInput` continuations (`CardEffects`) stay as they are: they produce a
   `Resolvable` that already receives the board when it is applied, and the data they capture (for
   example the looked cards of a reorder) belongs to the player who is choosing.

## Consequences

- A caller may replace hidden zones between pause and resume, and the paused effect resolves against
  what is there now. `MidChainCardInput.feature` covers a reorder finished against a changed deck.
- Continuations are easier to reason about: their result depends only on their inputs.
- Window control (`ChainController`) takes a `ChainHooks` record (`FoldEvents`, `Activate`) instead
  of a bare fold function, so a window opened anywhere (from `Game` or from `EventResolver`) can
  build its Activate continuation. The activation pipeline (`CardActivation`: activate from hand or
  field, apply a card's resolution, declare its chain link) works on `GameState` and is compiled
  before `EventResolver`, which ties the knot with mutually recursive functions (`chainHooks ()`,
  `activate`), not recursive values (warning 40) or module-level mutables (ADR 0004).
- The continuation shapes are unified further (a shared `Resume` abbreviation, an action-first
  `CardInput` continuation) in a follow-up change; this ADR is updated with it.
