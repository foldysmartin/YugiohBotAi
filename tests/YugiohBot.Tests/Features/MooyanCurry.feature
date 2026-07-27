Feature: Mooyan Curry

Scenario: After player target selection Mooyan with no responses resolves immediately
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "Mooyan Curry" in hand
    When the active player activates "Mooyan Curry" from hand
    And the active player selects player 1 allowing for fastActions
    Then player 1 has 8200 life points
    And player 1 graveyard top is "Mooyan Curry"
    And the chain is empty
    And no pending resolution is open
    And available actions do not include Pass

Scenario: Activate and select self gains 200 LP
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "Mooyan Curry" in hand
    When the active player activates "Mooyan Curry" from hand
    And the active player selects player 1
    Then player 1 has 8200 life points
    And player 1 graveyard top is "Mooyan Curry"

Scenario: Activate and select opponent gains 200 LP
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "Mooyan Curry" in hand
    When the active player activates "Mooyan Curry" from hand
    And the active player selects player 2
    Then player 2 has 8200 life points
    And player 1 graveyard top is "Mooyan Curry"

Scenario: Life points can exceed 8000
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 life points are 7900
    And the active player has spell "MooyanCurry" in hand
    When the active player activates "MooyanCurry" from hand
    And the active player selects player 1
    Then player 1 has 8100 life points

Scenario: Set face-down then activate same turn gains 200 LP
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "Mooyan Curry" in hand
    And the active player sets spell trap "Mooyan Curry" to zone 2
    When the active player activates "Mooyan Curry" from set zone
    And the active player selects player 1
    Then player 1 has 8200 life points
    And player 1 graveyard top is "Mooyan Curry"
    And player 1 has an empty spell trap zone 2

Scenario: Activate from hand uses leftmost spell trap zone
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zones 1,2,3,4 are occupied
    And the active player has spell "Mooyan Curry" in hand
    When the active player activates "Mooyan Curry" from hand
    And the active player selects player 1
    Then player 1 has 8200 life points
    And player 1 graveyard top is "Mooyan Curry"
    And player 1 has an empty spell trap zone 0

Scenario: Activate not available in battle phase
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "Mooyan Curry" in hand
    And the active player sets spell trap "Mooyan Curry" to zone 0
    And the active player ends their turn
    And the active player ends their turn
    And the active player enters Battle Phase
    Then Activate is not available for "Mooyan Curry"

Scenario: Activate not available on opponent turn
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "Mooyan Curry" in hand
    And the active player ends their turn
    Then Activate is not available for "Mooyan Curry"

Scenario: Activate from hand with all spell trap zones full is unavailable
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zones 0,1,2,3,4 are occupied
    And the active player has spell "Mooyan Curry" in hand
    Then Activate is not available for "Mooyan Curry"
