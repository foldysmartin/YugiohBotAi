Feature: Equip Chain

Scenario: After equip target selection with no responses Equip resolves immediately
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dark monster "Skull Servant" with 300 atk and 200 def
    And the active player has spell "Sword of Dark Destruction" in hand
    When the active player activates "Sword of Dark Destruction" from hand
    And the active player equips to "Skull Servant" allowing for fastActions
    Then "Sword of Dark Destruction" is equipped to "Skull Servant"
    And zone 0 has effective attack 700 and defense 0
    And the chain is empty
    And no pending resolution is open
    And available actions do not include Pass

Scenario: Just Desserts as CL2 resolves before Equip and SS1 cannot chain
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dark monster "Skull Servant" with 300 atk and 200 def
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    And player 2 has spell "BlueMedicine" in hand
    And the active player has spell "Sword of Dark Destruction" in hand
    When the active player activates "Sword of Dark Destruction" from hand
    And the active player equips to "Skull Servant" allowing for fastActions
    Then a fast-action window is open
    And the chain is not empty
    And the active player is player 2
    And available actions include Activate for "Just Desserts"
    And Activate is not available for "BlueMedicine"
    When the active player activates "Just Desserts" from set zone allowing for fastActions
    Then player 1 has 7500 life points
    And player 2 graveyard top is "Just Desserts"
    And "Sword of Dark Destruction" is equipped to "Skull Servant"
    And zone 0 has effective attack 700 and defense 0
    And the chain is empty
    And no pending resolution is open
