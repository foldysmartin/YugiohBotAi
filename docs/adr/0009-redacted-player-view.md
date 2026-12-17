# Players observe a redacted view, never the duel state

## Status

Accepted

## Context

`DuelState` holds everything: both hands, deck order, face-down cards, private deck looks, pending
resolutions with their continuations, and effect hooks. A player strategy that reads it can cheat
without meaning to, and a search agent that samples hidden information (Phase 1 MCTS) needs a precise
statement of what is known and what must be sampled.

## Decision

1. `YugiohBot.PlayerView` publishes `PlayerState`, the observation of one player, and the pure, total
   `PlayerView.project: PlayerId -> DuelState -> PlayerState`. It references only Duel and Board; it
   knows nothing of GameLoop, Cards or the agents that consume it (ADR 0005).
2. Redaction rules:
   - The viewer sees their own hand, field cards (set ones as `Set`), graveyard and deck contents.
     Deck contents are unordered (sorted by card id), and cards pulled out by a pending look are listed
     separately in `LookingAt`, in visibility-entry order.
   - The opponent's hand is a count; `Visible` lists only hand cards with a `Public` or
     `Private viewer` additional-visibility entry. The opponent's deck is a count that includes cards
     pulled out by their pending look.
   - Opponent face-down monsters, spells, traps and field spells carry no card data (`FaceDown`)
     unless publicly revealed (`Revealed`).
   - Face-up cards show card data; face-up monsters show effective attack and defense
     (`BoardQueries.monsterStats`) and their modifications.
   - Life points, turn, phase, chain card ids, game over and normal-summon availability are shown as
     on the board.
   - Pending resolutions, chain closures, effect hooks and the answering player are never shown.
3. `EventHistory` is `Duel.eventHistory` mapped to `PlayerEvent`, oldest first, the same for both
   viewers. Phase-entry and damage-timing events are dropped. `Set` drops the card id,
   `LookedAtDeck` keeps only the player, count and source card, and `PlacedOnDeckTop` keeps only the
   deck owner. The mapping matches every `Board.Event` case without a wildcard, so a new board event
   must decide how it is observed.
4. Card ids of cards that are or were on the field (summons, flips, attacks, modifications) stay in
   events. They are opaque: an id never reveals card data on its own.

5. `GameLoop.Player` is `PlayerState -> Action list -> Action`. `runDuel` projects the answering
   player's view on every decision and fails the duel with `InvalidOperationException` when a player
   returns an action outside the legal list; there is no retry. The console renders from
   `PlayerState`, so it shows an opponent's face-down cards as hidden.

## Consequences

- A strategy given a `PlayerState` cannot read hidden information by accident; the type has no path
  to it.
- The leak properties in `tests/YugiohBot.Tests/Property/PlayerViewInvariants.fs` enforce the rules
  over random engine-produced states for both viewers. There is no source-scanning architecture test
  for redaction; the properties are the enforcement.
- Adding a board event or zone field means deciding its visibility in `PlayerViewInternal`, and the
  compiler points at the event mapping.
