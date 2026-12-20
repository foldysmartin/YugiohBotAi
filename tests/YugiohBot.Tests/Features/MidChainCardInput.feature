Feature: Mid-chain Card Input

Scenario: Completing mid-chain deck reorder resumes remaining chain links
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And it is player 1's turn in Main Phase 1 on turn 2
    And player 2 spell trap zone 0 has face-down trap "Deck Peek" set on turn 0
    And the active player has spell "BlueMedicine" in hand
    When the active player activates "BlueMedicine" from hand allowing for fastActions
    And the active player activates "Deck Peek" from set zone allowing for fastActions
    Then resolving card is "Deck Peek"
    And only reorder deck actions are available for player 2
    When player 2 reorders deck top to "C", "A", "B", "D", "E"
    Then player 1 has 8400 life points
    And player 1 graveyard top is "BlueMedicine"
    And player 2 graveyard top is "Deck Peek"
    And the chain is empty
    And no pending resolution is open

# Between Deck Peek pausing and player 2 finishing the reorder, the cards beneath the looked-at
# ones settle in a different order. Finishing the reorder must use that current deck.
Scenario: Finishing a reorder uses the deck as it is now, not the paused deck
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F", "G", "H"
    And it is player 1's turn in Main Phase 1 on turn 2
    And player 2 spell trap zone 0 has face-down trap "Deck Peek" set on turn 0
    And the active player has spell "BlueMedicine" in hand
    When the active player activates "BlueMedicine" from hand allowing for fastActions
    And the active player activates "Deck Peek" from set zone allowing for fastActions
    Then resolving card is "Deck Peek"
    And only reorder deck actions are available for player 2
    # Deck Peek looked at A-E; F, G, H sit below them. Those three settle as H, G, F.
    When player 2 looked cards and deck are now ordered "A", "B", "C", "D", "E", "H", "G", "F" before the reorder is finished
    And player 2 reorders deck top to "C", "A", "B", "D", "E"
    Then player 2 deck top from top should be "C", "A", "B", "D", "E", "H", "G", "F"
    And the chain is empty
    And no pending resolution is open


# Deck Peek is the only chain link, so the chain is empty once the reorder is finished. The duel
# continues as after any chain in Main Phase: back to the trigger checkpoint, then the response
# windows. Player 2 still has Just Desserts set, so the opponent's window opens.
Scenario: A Main Phase chain that empties after a reorder opens the response windows
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And it is player 1's turn in Main Phase 1 on turn 2
    And player 2 spell trap zone 0 has face-down trap "Deck Peek" set on turn 0
    And player 2 spell trap zone 1 has face-down trap "Just Desserts" set on turn 0
    And the active player has monster "Dragon" in hand
    When the active player normal summons "Dragon" to zone 0 allowing for fastActions
    Then a fast-action window is open
    And the active player is player 2
    When the active player activates "Deck Peek" from set zone allowing for fastActions
    And the active player passes
    Then resolving card is "Deck Peek"
    And only reorder deck actions are available for player 2
    When player 2 reorders deck top to "C", "A", "B", "D", "E"
    Then the chain is empty
    And the phase is Main Phase 1
    And a fast-action window is open
    And the active player is player 2
    And available actions include Activate for "Just Desserts"
    When the active player passes
    Then available actions do not include Pass
    And the active player is player 1
    And available actions include EnterEndPhase

Scenario: A chain after an attack that empties after a reorder still runs the battle
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And it is player 1's turn in Battle Phase on turn 2
    And player 1 zone 0 already has a face-up attack monster "Scout" with 800 atk and 1000 def
    And opponent zone 0 already has a face-up attack monster "Weak" with 500 atk and 400 def
    And player 2 spell trap zone 0 has face-down trap "Deck Peek" set on turn 0
    When the active player attacks with "Scout" targeting opponent "Weak" allowing for fastActions
    Then a fast-action window is open
    And the active player is player 2
    When the active player activates "Deck Peek" from set zone allowing for fastActions
    Then resolving card is "Deck Peek"
    When player 2 reorders deck top to "C", "A", "B", "D", "E"
    Then player 2 has 7700 life points
    And player 2 graveyard top is "Weak"
    And the phase is Battle Phase Battle
    And the chain is empty
    And no pending resolution is open

Scenario: A Battle Start chain that empties after a reorder still enters the Battle Step
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And it is player 1's turn in Main Phase 1 on turn 2
    And player 2 spell trap zone 0 has face-down trap "Deck Peek" set on turn 0
    When the active player enters Battle Phase allowing for fastActions
    Then a fast-action window is open
    And the phase is Main Phase 1
    When the active player passes
    Then a fast-action window is open
    And the phase is Battle Phase Start
    When the active player activates "Deck Peek" from set zone allowing for fastActions
    Then resolving card is "Deck Peek"
    When player 2 reorders deck top to "C", "A", "B", "D", "E"
    Then the phase is Battle Phase Battle
    And the chain is empty
    And no pending resolution is open
    And available actions include EnterMainPhase2

Scenario: A Battle End chain that empties after a reorder still enters Main Phase 2
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And it is player 1's turn in Battle Phase on turn 2
    And player 2 spell trap zone 0 has face-down trap "Deck Peek" set on turn 0
    When the active player enters Main Phase 2 allowing for fastActions
    Then a fast-action window is open
    And the phase is Battle Phase Battle
    When the active player passes
    Then a fast-action window is open
    And the phase is Battle Phase End
    When the active player activates "Deck Peek" from set zone allowing for fastActions
    Then resolving card is "Deck Peek"
    When player 2 reorders deck top to "C", "A", "B", "D", "E"
    Then the phase is Main Phase 2
    And the chain is empty
    And no pending resolution is open

Scenario: An End Phase chain that empties after a reorder still ends the turn
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And it is player 1's turn in Main Phase 1 on turn 2
    And player 2 spell trap zone 0 has face-down trap "Deck Peek" set on turn 0
    When the active player ends their turn allowing for fastActions
    Then a fast-action window is open
    And the phase is Main Phase 1
    When the active player passes
    Then a fast-action window is open
    And the phase is End Phase
    When the active player activates "Deck Peek" from set zone allowing for fastActions
    Then resolving card is "Deck Peek"
    When player 2 reorders deck top to "C", "A", "B", "D", "E"
    Then the phase is Main Phase 1
    And turn number is 3
    And the active player is player 2
    And available actions do not include Pass

Scenario: A Draw Phase chain that empties after a reorder still enters Main Phase 1
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F", "G"
    And it is player 1's turn in Main Phase 1 on turn 2
    And player 2 spell trap zone 0 has face-down trap "Deck Peek" set on turn 0
    When the active player ends their turn allowing for fastActions
    And the active player passes
    And the active player passes
    Then a fast-action window is open
    And the phase is Draw Phase
    And turn number is 3
    And the active player is player 2
    When the active player activates "Deck Peek" from set zone allowing for fastActions
    Then resolving card is "Deck Peek"
    When player 2 reorders deck top to "D", "B", "C", "E", "F"
    Then the phase is Main Phase 1
    And turn number is 3
    And the active player is player 2
    And available actions do not include Pass

# Activating in the leave window cancels the phase change. Once the chain empties after the
# reorder, the turn player must answer again, so every listed Main Phase action can be applied.
Scenario: After a leave-window chain empties on a reorder the turn player answers again
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And it is player 1's turn in Main Phase 1 on turn 2
    And player 2 spell trap zone 0 has face-down trap "Deck Peek" set on turn 0
    And the active player has monster "Mon" in hand
    When the active player ends their turn allowing for fastActions
    Then a fast-action window is open
    And the active player is player 2
    When the active player activates "Deck Peek" from set zone allowing for fastActions
    Then resolving card is "Deck Peek"
    When player 2 reorders deck top to "C", "A", "B", "D", "E"
    Then the phase is Main Phase 1
    And no pending resolution is open
    And the active player is player 1
    And available actions include normal summon of "Mon"
    And every available action succeeds when applied

# Player 1's Test Destroy, chained to player 2's Deck Peek, resolves first and sends Deck Peek to the
# graveyard. Deck Peek still resolves, and its controller, player 2, orders the looked cards.
Scenario: A trap destroyed on the chain is still answered by its controller when it resolves
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And it is player 1's turn in Main Phase 1 on turn 2
    And player 2 spell trap zone 0 has face-down trap "Deck Peek" set on turn 0
    And player 1 spell trap zone 0 has face-down test trap "Test Destroy" for monster "Deck Peek" set on turn 0
    And the active player has monster "Dragon" in hand
    When the active player normal summons "Dragon" to zone 0 allowing for fastActions
    Then a fast-action window is open
    And the active player is player 1
    When the active player passes
    Then the active player is player 2
    When the active player activates "Deck Peek" from set zone allowing for fastActions
    Then a fast-action window is open
    And the active player is player 1
    When the active player activates "Test Destroy" from set zone allowing for fastActions
    Then resolving card is "Deck Peek"
    And player 2 graveyard top is "Deck Peek"
    And the active player is player 2
    And only reorder deck actions are available for player 2
    When player 2 reorders deck top to "C", "A", "B", "D", "E"
    Then player 2 deck top from top should be "C", "A", "B", "D", "E", "F"
    And player 1 graveyard top is "Test Destroy"
    And the chain is empty
