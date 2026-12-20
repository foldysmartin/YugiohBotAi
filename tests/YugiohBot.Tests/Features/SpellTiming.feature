Feature: Spell Timing

Scenario: SetSpellTrap in Main Phase 1 succeeds
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    When the active player sets spell trap "BlueMedicine" to zone 0
    Then card "BlueMedicine" is face-down in player 1 spell trap zone 0

Scenario: SetSpellTrap in Main Phase 2 succeeds
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And the active player enters Battle Phase
    And the active player enters Main Phase 2
    And the active player has spell "BlueMedicine" in hand
    When the active player sets spell trap "BlueMedicine" to zone 0
    Then card "BlueMedicine" is face-down in player 1 spell trap zone 0

Scenario: SetSpellTrap in Battle Phase fails
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And the active player enters Battle Phase
    And the active player has spell "BlueMedicine" in hand
    When the active player attempts to set spell trap "BlueMedicine"
    Then the action fails with ActionNotAvailable SetSpellTrap

Scenario: SetSpellTrap with no empty zones fails with ActionNotAvailable
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zones 0,1,2,3,4 are occupied
    And the active player has spell "BlueMedicine" in hand
    When the active player attempts to set spell trap "BlueMedicine"
    Then the action fails with ActionNotAvailable SetSpellTrap

Scenario: Activate in Main Phase 1 succeeds
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    When the active player activates "BlueMedicine" from hand allowing for fastActions
    Then player 1 has 8400 life points
    And the chain is empty
    And no pending resolution is open

Scenario: Activate in Battle Phase fails
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And the active player enters Battle Phase
    And the active player has spell "BlueMedicine" in hand
    When the active player attempts to activate "BlueMedicine" from hand
    Then the action fails with ActionNotAvailable Activate

Scenario: Same-turn set and activate succeeds
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    And the active player sets spell trap "BlueMedicine" to zone 3
    When the active player activates "BlueMedicine" from set zone
    Then player 1 has 8400 life points
    And player 1 graveyard top is "BlueMedicine"

Scenario: A spell in the opponent's hand cannot be activated
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 2 has spell "BlueMedicine" in hand
    When the active player attempts to activate "BlueMedicine" from player 2's hand
    Then the action fails with CardNotOnField

Scenario: A set spell in the opponent's spell and trap zone cannot be activated
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    And the active player sets spell trap "BlueMedicine" to zone 0
    And the active player ends their turn
    When the active player attempts to activate "BlueMedicine" from set zone
    Then the action fails with CannotActivate

Scenario: A set equip spell in the opponent's spell and trap zone cannot be activated
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dark monster "Skull Servant" with 300 atk and 200 def
    And the active player has spell "Sword of Dark Destruction" in hand
    And the active player sets spell trap "Sword of Dark Destruction" to zone 0
    And the active player ends their turn
    When the active player attempts to activate "Sword of Dark Destruction" from set zone
    Then the action fails with CannotActivate
