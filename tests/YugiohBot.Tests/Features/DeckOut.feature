Feature: Deck-Out
    Auto-draw at the start of a turn with an empty deck ends the game; the opponent wins.

Scenario: Deck-out via EnterEndPhase when new active player has empty deck
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 5 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    Then the game is over
    And player 1 wins by deck-out
    And no actions are available

Scenario: No actions are available after the game is over
    Given the game ended with player 2 winning
    Then no actions are available
    And attempting to end turn fails with GameIsOver
