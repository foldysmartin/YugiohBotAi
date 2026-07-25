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

Scenario: Flip Summon allowing for fastActions opens a response window
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense skelengel monster "Skelengel"
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    When the active player flips monster in zone 0 allowing for fastActions
    Then a fast-action window is open
    And the chain is not empty
    And the active player is player 2
    And available actions include Activate for "Just Desserts"
    And available actions include Pass

Scenario: Flip Summon still draws when Skelengel leaves the field mid-chain
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense skelengel monster "Skelengel"
    And player 2 spell trap zone 0 has face-down test trap "Test Destroy" for monster "Skelengel" set on turn 0
    When the active player flips monster in zone 0 allowing for fastActions
    Then the chain is not empty
    When the active player activates "Test Destroy" from set zone allowing for fastActions
    And the active player passes
    And the active player passes
    Then zone 0 is empty
    And player 1 graveyard top is "Skelengel"
    And player 2 graveyard top is "Test Destroy"
    And player 1 has 7 cards in hand
    And player 1 has 3 cards in deck
    And the chain is empty
    And no pending resolution is open
