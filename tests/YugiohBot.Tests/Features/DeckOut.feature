Feature: Deck-Out
    Drawing with an empty deck ends the game; the opponent wins.

Scenario: Drawing with an empty deck ends the game
    Given player 1 is in Draw Phase with 0 cards in deck and 5 cards in hand
    When player 1 draws
    Then the game is over
    And player 2 wins by deck-out
    And the phase is still Draw Phase
    And player 1 has 0 cards in deck
    And player 1 has 5 cards in hand

Scenario: No actions are available after the game is over
    Given the game ended with player 2 winning
    Then no actions are available
    And attempting to draw fails with GameIsOver
    And attempting to end the phase fails with GameIsOver
