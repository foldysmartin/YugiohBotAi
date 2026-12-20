Feature: Spell Zones

Scenario: A new game has empty spell trap zones and field zone for both players
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    Then player 1 has 5 empty spell trap zones
    And player 2 has 5 empty spell trap zones
    And player 1 field zone is empty
    And player 2 field zone is empty

Scenario: A set spell trap is found in its spell trap zone
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zone 2 has face-down spell "TestTrap"
    Then card "TestTrap" is in player 1 spell trap zone 2

Scenario: A field spell is found in the field zone
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 field zone has face-up field spell "TestField"
    Then card "TestField" is in player 1 field zone

Scenario: A field spell sent to graveyard leaves field zone and appears in graveyard
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 field zone has face-up field spell "GraveField"
    And the active player has field spell "NewField" in hand
    When the active player sets spell trap "NewField"
    Then card "NewField" is face-down in player 1 field zone
    And player 1 graveyard top is "GraveField"

Scenario: Blue Medicine set face-down occupies spell trap zone
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    And the active player sets spell trap "BlueMedicine" to zone 2
    Then card "BlueMedicine" is face-down in player 1 spell trap zone 2

Scenario: Forest set face-down occupies field zone
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has field spell "Forest" in hand
    And the active player sets spell trap "Forest"
    Then card "Forest" is face-down in player 1 field zone

Scenario: SelectSpellTrapZone offered when multiple empty zones
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    When the active player sets spell trap "BlueMedicine"
    Then pending zone selection is required
    And available actions include SelectSpellTrapZone for zone 0
    And available actions include SelectSpellTrapZone for zone 1

Scenario: Auto-pick when only one empty zone
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zones 0,1,2,3 are occupied
    And the active player has spell "BlueMedicine" in hand
    When the active player sets spell trap "BlueMedicine"
    Then no pending zone selection is required
    And card "BlueMedicine" is face-down in player 1 spell trap zone 4

Scenario: Forest set replaces existing field zone card
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 field zone has face-up field spell "OldField"
    And the active player has field spell "Forest" in hand
    When the active player sets spell trap "Forest"
    Then player 1 graveyard top is "OldField"
    And card "Forest" is face-down in player 1 field zone

Scenario: A face-up spell on the field is not offered for activation again
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zone 0 has face-up spell "Blue Medicine"
    Then Activate is not available for "Blue Medicine"
