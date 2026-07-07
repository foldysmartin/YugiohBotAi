Feature: Blue Medicine

Scenario: Activating a spell that gains life points increases life points by 400
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    When the active player activates "BlueMedicine" from hand
    Then player 1 has 8400 life points
    And player 1 graveyard top is "BlueMedicine"

Scenario: Life points can exceed 8000
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 life points are 7800
    And the active player has spell "BlueMed" in hand
    When the active player activates "BlueMed" from hand
    Then player 1 has 8200 life points

Scenario: Activate from hand uses leftmost spell trap zone
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zones 1,2,3,4 are occupied
    And the active player has spell "BlueMedicine" in hand
    When the active player activates "BlueMedicine" from hand
    Then player 1 has 8400 life points
    And player 1 graveyard top is "BlueMedicine"
    And player 1 has an empty spell trap zone 0

Scenario: Activate from hand with all spell trap zones full is unavailable
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zones 0,1,2,3,4 are occupied
    And the active player has spell "BlueMedicine" in hand
    Then Activate is not available for "BlueMedicine"

Scenario: Set face-down then activate same turn gains life points
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    And the active player sets spell trap "BlueMedicine" to zone 2
    When the active player activates "BlueMedicine" from set zone
    Then player 1 has 8400 life points
    And player 1 graveyard top is "BlueMedicine"
    And player 1 has an empty spell trap zone 2

Scenario: Activate from set zone flips and resolves
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    And the active player sets spell trap "BlueMedicine" to zone 1
    When the active player activates "BlueMedicine" from set zone
    Then player 1 has 8400 life points
    And player 1 graveyard top is "BlueMedicine"
    And player 1 has an empty spell trap zone 1

Scenario: Activate not available in battle phase
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    And the active player sets spell trap "BlueMedicine" to zone 0
    And the active player ends their turn
    And the active player ends their turn
    And the active player enters Battle Phase
    Then Activate is not available for "BlueMedicine"

Scenario: Activate not available on opponent turn
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    And the active player ends their turn
    Then Activate is not available for "BlueMedicine"
