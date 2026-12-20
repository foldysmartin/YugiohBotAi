Feature: EventHistory

# Minimal §6.1 coverage: createGame seed, Pass-yield Enter Battle order, chain Activated…Resolved.

Scenario: createGame seeds history with board-changing draw and Main Phase 1 events
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    Then the event history contains EnterDrawPhase
    And the event history contains EnterMainPhase1 after EnterDrawPhase
    And the phase is Main Phase 1

Scenario: Pass-yield Enter Battle records Start then Battle step in order
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player enters Battle Phase
    Then the phase is Battle Phase Battle
    And the event history contains EnterBattlePhaseStart
    And the event history contains EnterBattleStep after EnterBattlePhaseStart

Scenario: Chain resolve records Activated and Resolved for Just Desserts
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    And player 2 has spell "BlueMedicine" in hand
    And player 1 zone 0 already has a face-up attack monster "Alpha" with 1000 atk and 1000 def
    And the active player has spell "BlueMedicine" in hand
    When the active player activates "BlueMedicine" from hand allowing for fastActions
    Then a fast-action window is open
    When the active player activates "Just Desserts" from set zone allowing for fastActions
    Then the chain is empty
    And the event history contains Activated for "Just Desserts"
    And the event history contains Resolved for "Just Desserts" following Activated for "Just Desserts"

Scenario: Each turn start records Main Phase 1 once
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    Then the event history contains EnterMainPhase1 3 times
