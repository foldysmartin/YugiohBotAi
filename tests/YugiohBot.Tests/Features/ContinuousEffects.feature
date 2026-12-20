Feature: Continuous effects
    Continuous effects are applied after each board-changing event, from face-up cards on either
    player's field only. The self-destructing test cards destroy themselves whenever their continuous effect is applied.

Scenario: A face-up monster's continuous effect is applied
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 zone 1 already has a face-up attack monster "Self-Destruct Monster" that destroys itself when its continuous effect is applied
    And the active player has beast monster "Wolf" with 1000 atk and 800 def in hand
    When the active player normal summons "Wolf" to zone 0
    Then player 1 graveyard top is "Self-Destruct Monster"

Scenario: A face-down monster's continuous effect is not applied
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 zone 1 already has a face-down defense monster "Self-Destruct Monster" that destroys itself when its continuous effect is applied
    And the active player has beast monster "Wolf" with 1000 atk and 800 def in hand
    When the active player normal summons "Wolf" to zone 0
    Then player 1 zone 1 has a face-down defense monster "Self-Destruct Monster"

Scenario: A set trap's continuous effect is not applied
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zone 0 has face-down trap "Self-Destruct Trap" that destroys itself when its continuous effect is applied
    And the active player has beast monster "Wolf" with 1000 atk and 800 def in hand
    When the active player normal summons "Wolf" to zone 0
    Then card "Self-Destruct Trap" is face-down in player 1 spell trap zone 0

Scenario: A set field spell's continuous effect is not applied
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 field zone has face-down field spell "Self-Destruct Field" that destroys itself when its continuous effect is applied
    And the active player has beast monster "Wolf" with 1000 atk and 800 def in hand
    When the active player normal summons "Wolf" to zone 0
    Then card "Self-Destruct Field" is face-down in player 1 field zone
