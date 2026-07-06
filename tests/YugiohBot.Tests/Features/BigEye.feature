Feature: Big Eye look and reorder

Scenario: Main Phase flip reorders deck top
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And player 2 zone 0 already has a face-down defense look-reorder monster "Big Eye"
    When player 2 flips monster in zone 0
    Then resolving card is "Big Eye"
    And only reorder deck actions are available for player 2
    When player 2 reorders deck top to "C", "A", "B", "D", "E"
    Then player 2 deck top from top should be "C", "A", "B", "D", "E", "F"
    And resolving card is none

Scenario: Battle flip reorders deck top
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And it is player 1's turn in Battle Phase on turn 2
    And player 1 zone 0 already has a face-up attack monster "Knight" with 2000 atk and 1000 def
    And player 2 zone 0 already has a face-down defense look-reorder monster "Big Eye" with 1200 atk and 1000 def
    When player 1 attacks with "Knight" targeting opponent "Big Eye"
    Then player 2 zone 0 has a face-up defense monster "Big Eye"
    And battle flip effect opened after damage calculation
    And resolving card is "Big Eye"
    And only reorder deck actions are available for player 2
    When player 2 reorders deck top to "C", "A", "B", "D", "E"
    Then player 2 deck top from top should be "C", "A", "B", "D", "E", "F"
    And resolving card is none
    And the phase is Battle Phase
    And opponent zone 0 is empty

Scenario: Face-down Big Eye is face-up before battle flip effect
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And it is player 1's turn in Battle Phase on turn 2
    And player 1 zone 0 already has a face-up attack monster "Scout" with 800 atk and 1000 def
    And player 2 zone 0 already has a face-down defense look-reorder monster "Big Eye" with 1200 atk and 1000 def
    When player 1 attacks with "Scout" targeting opponent "Big Eye"
    Then player 2 zone 0 has a face-up defense monster "Big Eye"
    And battle flip effect opened after damage calculation
    And resolving card is "Big Eye"

Scenario: Big Eye destroyed in battle still reorders
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And it is player 1's turn in Battle Phase on turn 2
    And player 1 zone 0 already has a face-up attack monster "Knight" with 2000 atk and 1000 def
    And player 2 zone 0 already has a face-down defense look-reorder monster "Big Eye" with 1200 atk and 1000 def
    When player 1 attacks with "Knight" targeting opponent "Big Eye"
    Then player 2 zone 0 has a face-up defense monster "Big Eye"
    And battle flip effect opened after damage calculation
    And only reorder deck actions are available for player 2
    When player 2 reorders deck top to "C", "A", "B", "D", "E"
    Then player 2 deck top from top should be "C", "A", "B", "D", "E", "F"
    And player 2 zone 0 is empty
    And player 2 graveyard top is "Big Eye"

Scenario: Decision player is Big Eye controller
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And it is player 1's turn in Battle Phase on turn 2
    And player 1 zone 0 already has a face-up attack monster "Knight" with 2000 atk and 1000 def
    And player 2 zone 0 already has a face-down defense look-reorder monster "Big Eye" with 1200 atk and 1000 def
    When player 1 attacks with "Knight" targeting opponent "Big Eye"
    Then the active player is player 2
    And only reorder deck actions are available for player 2

Scenario: Empty deck flip resolves immediately
    Given player 1 has an empty deck on turn 2
    And player 1 zone 0 already has a face-down defense look-reorder monster "Big Eye"
    When player 1 flips monster in zone 0
    Then no pending resolution is open
    And zone 0 has a face-up attack monster "Big Eye"

Scenario: Single card deck flip places one card
    Given player 1 deck top to bottom is "A"
    And player 1 zone 0 already has a face-down defense look-reorder monster "Big Eye"
    When player 1 flips monster in zone 0
    Then only reorder deck actions are available for player 1
    When player 1 reorders deck top to "A"
    Then player 1 deck top from top should be "A"
    And resolving card is none

Scenario: Invalid placement returns InvalidPlacedOnDeckTop
    Given player 1 deck top to bottom is "A", "B", "C"
    And player 1 zone 0 already has a face-down defense look-reorder monster "Big Eye"
    And player 1 has deck card "X" registered
    When player 1 flips monster in zone 0
    When player 1 attempts to place deck card "X"
    Then the action fails with InvalidPlacedOnDeckTop

Scenario: Only reorder deck actions available during pending
    Given player 1 deck top to bottom is "A", "B", "C"
    And player 1 zone 0 already has a face-down defense look-reorder monster "Big Eye"
    When player 1 flips monster in zone 0
    Then only reorder deck actions are available for player 1
    And EnterEndPhase is not available

Scenario: Illegal card not in actions
    Given player 1 deck top to bottom is "A", "B", "C"
    And player 1 zone 0 already has a face-down defense look-reorder monster "Big Eye"
    And player 1 has deck card "X" registered
    When player 1 flips monster in zone 0
    Then place deck card "X" is not available for player 1

Scenario: Partial deck flip looks at all cards
    Given player 1 deck top to bottom is "A", "B", "C"
    And player 1 zone 0 already has a face-down defense look-reorder monster "Big Eye"
    When player 1 flips monster in zone 0
    Then only reorder deck actions are available for player 1
    And reorder deck actions count is 3
    When player 1 reorders deck top to "C", "A", "B"
    Then player 1 deck top from top should be "C", "A", "B"
    And resolving card is none

Scenario: Invalid placement during multi-step reorder
    Given player 1 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And player 1 zone 0 already has a face-down defense look-reorder monster "Big Eye"
    And player 1 has deck card "X" registered
    When player 1 flips monster in zone 0
    And player 1 places deck card "A"
    When player 1 attempts to place deck card "X"
    Then the action fails with InvalidPlacedOnDeckTop
