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

## Decision

1. Every `PendingResolution` continuation takes the state to resume from as an argument. None reads a
   state captured when the pause was created. The shared shape is the abbreviation
   `Resume = GameState -> Result<GameState, DuelError>`: `FastActionWindow` carries `afterChain: Resume`
   and `onPassClose: Resume`, and `CardInput` carries `onChoice: Action -> Resume`, so the engine calls
   `onChoice action state` with the chosen action first and the state to resume from last.
2. The pause site sets `GameState.AnsweringPlayer` before pausing; continuations leave it unchanged, so
   resuming from a supplied state cannot re-apply an owner override taken from a stale copy.
3. Card-level `AwaitingInput` continuations (`CardEffects`) stay as they are: they produce a
   `Resolvable` that already receives the board when it is applied, and the data they capture (for
   example the looked cards of a reorder) belongs to the player who is choosing.

## Consequences

- A caller may replace hidden zones between pause and resume, and the paused effect resolves against
  what is there now. `MidChainCardInput.feature` covers a reorder finished against a changed deck.
- A chain resolves only after both players pass in a row. Until then the players take turns, each
  able to add a card to the chain. Once both pass, the chain resolves from the last card added to the
  first. Some cards ask their controller to choose something as they resolve, such as a target or the
  order of cards. After that choice, the rest of the chain resolves as normal, and the game then
  carries on from where the chain started. Before this change, a chain whose last card to resolve
  asked for a choice left the game stuck outside the Main Phase. `MidChainCardInput.feature` covers
  this in each phase.
- Continuations are easier to reason about: their result depends only on their inputs.
- One continuation shape (`Resume`) covers every pause, so the window and phase helpers in the
  engine take and pass `Resume` values instead of spelling out the function type.
