Feature: Chain Priority

Scenario: After Normal Spell activate opponent is offered Pass first
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    When the active player activates "BlueMedicine" from hand without resolving the chain
    Then a fast-action window is open
    And the active player is player 2
    And available actions include Pass
    And EnterEndPhase is not available
    And the chain is not empty

Scenario: Both players Pass resolves Normal Spell LIFO
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    When the active player activates "BlueMedicine" from hand without resolving the chain
    And the active player passes
    And the active player passes
    Then player 1 has 8400 life points
    And player 1 graveyard top is "BlueMedicine"
    And the chain is empty
    And the active player is player 1
    And no pending resolution is open

Scenario: Pass when no window is not available
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    When the active player attempts to pass
    Then the action fails with ActionNotAvailable Pass
