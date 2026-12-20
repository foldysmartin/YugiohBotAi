Feature: Continuous effects
    Continuous effects are applied after each board-changing event, from face-up cards on either
    player's field only. The aura test cards destroy themselves whenever their continuous effect is applied.

Scenario: A face-up monster's continuous effect is applied
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 zone 1 already has a face-up attack aura monster "Aura"
    And the active player has beast monster "Wolf" with 1000 atk and 800 def in hand
    When the active player normal summons "Wolf" to zone 0
    Then player 1 graveyard top is "Aura"

Scenario: A face-down monster's continuous effect is not applied
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 zone 1 already has a face-down defense aura monster "Aura"
    And the active player has beast monster "Wolf" with 1000 atk and 800 def in hand
    When the active player normal summons "Wolf" to zone 0
    Then player 1 zone 1 has a face-down defense monster "Aura"

Scenario: A set trap's continuous effect is not applied
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zone 0 has face-down aura trap "Aura Trap"
    And the active player has beast monster "Wolf" with 1000 atk and 800 def in hand
    When the active player normal summons "Wolf" to zone 0
    Then card "Aura Trap" is face-down in player 1 spell trap zone 0

Scenario: A set field spell's continuous effect is not applied
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 field zone has face-down aura field spell "Aura Field"
    And the active player has beast monster "Wolf" with 1000 atk and 800 def in hand
    When the active player normal summons "Wolf" to zone 0
    Then card "Aura Field" is face-down in player 1 field zone
