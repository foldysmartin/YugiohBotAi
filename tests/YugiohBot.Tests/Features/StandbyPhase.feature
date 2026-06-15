Feature: Standby Phase

Scenario: Game starts in Standby on turn 1
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    Then the phase is Standby Phase
    And turn number is 1
    And the active player is player 1
    And available actions include EndPhase

Scenario: End Standby moves to Main
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends the phase
    Then the phase is Main Phase
    And no actions are available
