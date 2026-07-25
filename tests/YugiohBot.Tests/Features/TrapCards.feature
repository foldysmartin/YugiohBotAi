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
