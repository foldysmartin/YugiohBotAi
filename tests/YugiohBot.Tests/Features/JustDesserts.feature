Feature: Just Desserts

Scenario: Two face-up opponent monsters inflict 1000 damage and trap goes to GY
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 1
    And opponent zone 0 already has a face-up attack monster "Alpha" with 1000 atk and 1000 def
    And opponent zone 1 already has a face-up attack monster "Beta" with 1000 atk and 1000 def
    When the active player activates "Just Desserts" from set zone
    Then player 1 has 7000 life points
    And player 2 graveyard top is "Just Desserts"

Scenario: Face-down opponent monster counts for damage
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 1
    And opponent zone 0 already has a face-down defense monster "Hidden" with 1000 atk and 1000 def
    When the active player activates "Just Desserts" from set zone
    Then player 1 has 7500 life points
    And player 2 graveyard top is "Just Desserts"

Scenario: Zero opponent monsters deals no damage and trap still goes to GY
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 1
    When the active player activates "Just Desserts" from set zone
    Then player 1 has 8000 life points
    And player 2 graveyard top is "Just Desserts"

Scenario: Just Desserts counts opponent monsters at chain resolution not declaration
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zone 0 has face-down test trap "Test Destroy" for monster "Alpha" set on turn 0
    And the active player ends their turn
    And opponent zone 0 already has a face-up attack monster "Alpha" with 1000 atk and 1000 def
    And opponent zone 1 already has a face-up attack monster "Beta" with 1000 atk and 1000 def
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 1
    When the active player activates "Just Desserts" from set zone allowing for fastActions
    And the active player activates "Test Destroy" from set zone allowing for fastActions
    And the active player passes
    And the active player passes
    Then player 1 has 7500 life points
    And opponent zone 0 is empty
    And player 1 graveyard top is "Test Destroy"
    And player 2 graveyard top is "Just Desserts"
    And the chain is empty
    And no pending resolution is open
