Feature: Chain Priority

Scenario: After Normal Spell activate with opponent trap opponent answers first
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    And the active player has spell "BlueMedicine" in hand
    When the active player activates "BlueMedicine" from hand allowing for fastActions
    Then a fast-action window is open
    And the active player is player 2
    And available actions include Activate for "Just Desserts"
    And available actions include Pass
    And EnterEndPhase is not available
    And the chain is not empty

Scenario: Normal Spell with no responses resolves immediately
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    When the active player activates "BlueMedicine" from hand allowing for fastActions
    Then player 1 has 8400 life points
    And player 1 graveyard top is "BlueMedicine"
    And the chain is empty
    And the active player is player 1
    And no pending resolution is open
    And available actions do not include Pass

Scenario: Opponent Pass resolves Normal Spell then M4 opens for remaining trap
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    And the active player has spell "BlueMedicine" in hand
    When the active player activates "BlueMedicine" from hand allowing for fastActions
    And the active player passes
    Then player 1 has 8400 life points
    And player 1 graveyard top is "BlueMedicine"
    And card "Just Desserts" is face-down in player 2 spell trap zone 0
    And the chain is empty
    And a fast-action window is open
    And the active player is player 2
    And available actions include Activate for "Just Desserts"
    And available actions include Pass
    When the active player passes
    Then the active player is player 1
    And no pending resolution is open
    And available actions do not include Pass

Scenario: Pass when no window is not available
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    When the active player attempts to pass
    Then the action fails with ActionNotAvailable Pass

Scenario: The opponent of the activating player answers first even when both players can respond
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zone 0 has face-down trap "Own Desserts" set on turn 0
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    And the active player has spell "BlueMedicine" in hand
    When the active player activates "BlueMedicine" from hand allowing for fastActions
    Then a fast-action window is open
    And the active player is player 2
    And available actions include Activate for "Just Desserts"
    And Activate is not available for "Own Desserts"

Scenario: After the opponent chains, the player who started the chain answers next
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zone 0 has face-down trap "Own Desserts" set on turn 0
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    And player 2 spell trap zone 1 has face-down trap "Second Desserts" set on turn 0
    And the active player has spell "BlueMedicine" in hand
    When the active player activates "BlueMedicine" from hand allowing for fastActions
    And the active player activates "Just Desserts" from set zone allowing for fastActions
    Then a fast-action window is open
    And the active player is player 1
    And available actions include Activate for "Own Desserts"
    And Activate is not available for "Second Desserts"
