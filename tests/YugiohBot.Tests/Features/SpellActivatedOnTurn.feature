Feature: Spell Activated On Turn

Scenario: Activate from hand records ActivatedOnTurn as the current turn
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dark monster "Skull Servant" with 300 atk and 200 def
    And the active player has spell "Sword of Dark Destruction" in hand
    When the active player activates "Sword of Dark Destruction" from hand
    And the active player equips to "Skull Servant"
    Then "Sword of Dark Destruction" is equipped to "Skull Servant"
    And "Sword of Dark Destruction" ActivatedOnTurn is 1
    And "Sword of Dark Destruction" SetOnTurn is none

Scenario: Face-down Set leaves ActivatedOnTurn none and records SetOnTurn
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    When the active player sets spell trap "BlueMedicine" to zone 0
    Then card "BlueMedicine" is face-down in player 1 spell trap zone 0
    And "BlueMedicine" ActivatedOnTurn is none
    And "BlueMedicine" SetOnTurn is 1
