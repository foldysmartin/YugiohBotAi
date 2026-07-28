Feature: Mid-chain Game Over

Scenario: Trap burn to zero LP aborts remaining chain links
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 life points are 500
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    And player 1 zone 0 already has a face-up attack monster "Alpha" with 1000 atk and 1000 def
    And the active player has spell "BlueMedicine" in hand
    When the active player activates "BlueMedicine" from hand allowing for fastActions
    And the active player activates "Just Desserts" from set zone allowing for fastActions
    Then the game is over with player 2 winning by life points
    And player 1 has 0 life points
    And player 1 graveyard is empty
    And player 2 graveyard top is "Just Desserts"
    And the chain is empty
    And no pending resolution is open

Scenario: Mid-chain Game Over on phase-exit window does not apply the phase change
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And player 2 life points are 500
    And player 1 spell trap zone 0 has face-down trap "Just Desserts" set on turn 1
    And player 2 zone 0 already has a face-up attack monster "Alpha" with 1000 atk and 1000 def
    And it is player 2's turn in Battle Phase on turn 2
    When the active player enters Main Phase 2 allowing for fastActions
    Then a fast-action window is open
    And the phase is Battle Phase Battle
    And the active player is player 1
    And available actions include Activate for "Just Desserts"
    When the active player activates "Just Desserts" from set zone allowing for fastActions
    Then the game is over with player 1 winning by life points
    And player 2 has 0 life points
    And the phase is Battle Phase Battle
    And the chain is empty
    And no pending resolution is open
    And no actions are available
    And EnterMainPhase2 is not available
