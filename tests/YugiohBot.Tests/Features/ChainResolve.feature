Feature: Chain Resolve

Scenario: Just Desserts as CL2 resolves before Blue Medicine and SS1 cannot chain
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    And player 2 has spell "BlueMedicine" in hand
    And player 1 zone 0 already has a face-up attack monster "Alpha" with 1000 atk and 1000 def
    And the active player has spell "BlueMedicine" in hand
    When the active player activates "BlueMedicine" from hand allowing for fastActions
    Then a fast-action window is open
    And the active player is player 2
    And available actions include Activate for "Just Desserts"
    And Activate is not available for "BlueMedicine"
    When the active player activates "Just Desserts" from set zone allowing for fastActions
    And the active player passes
    And the active player passes
    Then player 1 has 7900 life points
    And player 1 graveyard top is "BlueMedicine"
    And player 2 graveyard top is "Just Desserts"
    And the chain is empty
    And no pending resolution is open
