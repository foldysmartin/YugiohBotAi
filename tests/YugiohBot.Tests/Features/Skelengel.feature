Feature: Skelengel flip draw

Scenario: Flip Summon draws one card
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense skelengel monster "Skelengel"
    When the active player flips monster in zone 0
    Then player 1 has 7 cards in hand
    And player 1 has 3 cards in deck
    And zone 0 has a face-up attack monster "Skelengel"
    And resolving card is none
    And the chain is empty
    And no pending resolution is open

Scenario: Flip Summon with empty deck causes DeckOut
    Given player 1 has an empty deck on turn 2
    And player 1 zone 0 already has a face-down defense skelengel monster "Skelengel"
    When player 1 flips monster in zone 0
    Then the game is over
    And player 2 wins by deck-out

Scenario: Battle flip draws one card without a chain
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And it is player 1's turn in Battle Phase on turn 2
    And player 1 zone 0 already has a face-up attack monster "Scout" with 300 atk and 1000 def
    And opponent zone 0 already has a face-down defense skelengel monster "Skelengel" with 900 atk and 400 def
    When player 1 attacks with "Scout" targeting opponent "Skelengel"
    Then player 2 zone 0 has a face-up defense monster "Skelengel"
    And player 2 has 7 cards in hand
    And player 2 has 3 cards in deck
    And the chain is empty
    And no pending resolution is open
