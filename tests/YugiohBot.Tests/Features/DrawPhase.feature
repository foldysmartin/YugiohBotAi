Feature: Draw Phase
    Players draw one card during their Draw Phase, then move to Standby Phase.

Scenario: Drawing advances to Standby Phase
    Given player 1 is in Draw Phase with 3 cards in deck and 2 cards in hand
    When player 1 draws
    Then the phase is Standby Phase
    And player 1 has 2 cards in deck
    And player 1 has 3 cards in hand

Scenario: Cannot draw outside Draw Phase
    Given the game is in Standby Phase
    When the active player attempts to draw
    Then the action fails with ActionNotAvailable Draw

Scenario: Cannot end phase during Draw Phase
    Given player 1 is in Draw Phase with 3 cards in deck and 2 cards in hand
    When the active player attempts to end the phase
    Then the action fails with ActionNotAvailable EndPhase
