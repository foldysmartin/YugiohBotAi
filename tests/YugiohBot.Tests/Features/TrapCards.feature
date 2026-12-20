Feature: Trap Cards

Scenario: Player can Set Just Desserts from hand in Main Phase
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has trap "Just Desserts" in hand
    When the active player sets spell trap "Just Desserts" to zone 0
    Then card "Just Desserts" is face-down in player 1 spell trap zone 0
    And "Just Desserts" SetOnTurn is 1
    And "Just Desserts" ActivatedOnTurn is none

Scenario: Activate from hand is never available for a trap
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has trap "Just Desserts" in hand
    Then Activate is not available for "Just Desserts"

Scenario: Activate from set records ActivatedOnTurn and keeps SetOnTurn
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has trap "Just Desserts" in hand
    And the active player sets spell trap "Just Desserts" to zone 0
    And the active player ends their turn
    And player 2 spell trap zone 1 has face-down test trap "Test Destroy" for monster "Alpha" set on turn 1
    And player 1 zone 0 already has a face-up attack monster "Alpha" with 1000 atk and 1000 def
    And the active player ends their turn
    When the active player activates "Just Desserts" from set zone allowing for fastActions
    Then a fast-action window is open
    And the chain is not empty
    And "Just Desserts" ActivatedOnTurn is 3
    And "Just Desserts" SetOnTurn is 1

Scenario: Same-turn Activate via apply returns CannotActivate
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has trap "Just Desserts" in hand
    And the active player sets spell trap "Just Desserts" to zone 0
    When the active player attempts to activate "Just Desserts" from set zone
    Then the action fails with CannotActivate

Scenario: A Trap in hand cannot be Special Summoned
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has trap "Just Desserts" in hand
    Then SpecialSummon is not available for "Just Desserts"

Scenario: A face-up trap on the field cannot be activated again
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zone 0 has face-up trap "Just Desserts" set on turn 0
    When the active player attempts to activate "Just Desserts" from set zone
    Then the action fails with CannotActivate
