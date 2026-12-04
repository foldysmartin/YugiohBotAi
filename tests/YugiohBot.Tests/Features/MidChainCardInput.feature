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

