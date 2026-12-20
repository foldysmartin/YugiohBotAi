Feature: Trap Timing

Scenario: Set trap cannot Activate the same turn
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has trap "Just Desserts" in hand
    And the active player sets spell trap "Just Desserts" to zone 0
    Then Activate is not available for "Just Desserts"

Scenario: After turn advances trap can Activate in free Main Phase
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has trap "Just Desserts" in hand
    And the active player sets spell trap "Just Desserts" to zone 0
    And the active player ends their turn
    Then the active player is player 2
    And turn number is 2
    And Activate is not available for "Just Desserts"
    When the active player ends their turn
    Then the active player is player 1
    And turn number is 3
    And Activate is available for "Just Desserts"

Scenario: Trap can Activate in a window on opponent turn after set-turn lock
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has trap "Just Desserts" in hand
    And the active player sets spell trap "Just Desserts" to zone 0
    And the active player ends their turn
    And the active player has monster "Dragon" in hand
    And the active player normal summons "Dragon" to zone 0 allowing for fastActions
    Then the active player is player 1
    And available actions include Activate for "Just Desserts"
    And available actions include Pass

Scenario: During Battle Phase trap Activate is not available
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 1
    And the active player enters Battle Phase
    Then Activate is not available for "Just Desserts"

# In-battle Activate stays blocked; only the exit-Battle opportunity window (below) opens trap timing.
Scenario: Exit-Battle Activate cancels phase change and returns to Battle idle
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 1
    And the active player enters Battle Phase
    When the active player enters Main Phase 2 allowing for fastActions
    Then a fast-action window is open
    And the phase is Battle Phase Battle
    And available actions include Activate for "Just Desserts"
    When the active player activates "Just Desserts" from set zone allowing for fastActions
    Then player 2 graveyard top is "Just Desserts"
    And the phase is Battle Phase Battle
    And no pending resolution is open
    And the chain is empty
    And available actions include EnterMainPhase2
    And available actions do not include Pass

Scenario: Exit-Battle Pass-through reaches Main Phase 2
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 1
    And the active player enters Battle Phase
    When the active player enters Main Phase 2 allowing for fastActions
    Then a fast-action window is open
    And the phase is Battle Phase Battle
    And available actions include Activate for "Just Desserts"
    When the active player passes
    Then a fast-action window is open
    And the phase is Battle Phase End
    And available actions include Activate for "Just Desserts"
    When the active player passes
    Then the phase is Main Phase 2
    And no pending resolution is open
    And the chain is empty
    And available actions do not include Pass
    And available actions include EnterEndPhase

Scenario: A set trap is activatable even when an earlier set trap in the row is not yet eligible
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zone 0 has face-down trap "Fresh Trap" set on turn 1
    And player 1 spell trap zone 1 has face-down trap "Seasoned Trap" set on turn 0
    Then Activate is available for "Seasoned Trap"
    And Activate is not available for "Fresh Trap"
