Feature: Automatic Draw
    Draw resolution happens internally at the start of each turn; there is no Draw action.
    EnterEndPhase commits End Phase then TurnEnded then Draw Phase (Drawn when TurnNumber > 1);
    empty Ep/D fast windows auto-skip so callers only observe idle Main Phase 1.

Scenario: Turn 1 first player does not draw on create
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    Then the phase is Main Phase 1
    And turn number is 1
    And player 1 has 5 cards in hand
    And player 1 has 5 cards in deck

Scenario: After EnterEndPhase new active player on turn 2 draws one card
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    Then the active player is player 2
    And turn number is 2
    And the phase is Main Phase 1
    And player 2 has 6 cards in hand
    And player 2 has 4 cards in deck

Scenario: Turn 2 plus player starts Main Phase 1 with increased hand count
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    Then the active player is player 1
    And turn number is 3
    And the phase is Main Phase 1
    And player 1 has 6 cards in hand
    And player 1 has 4 cards in deck
