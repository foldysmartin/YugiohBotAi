Feature: Field target filters

# Field.faceUp, Field.faceDown and Field.anyOf, observed through the targets a flip effect offers.

Scenario: Field.faceUp offers face-up monsters and face-up spells and traps only
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And player 1 zone 0 already has a face-down defense monster "Destroy One On Flip" that destroys one face-up card when flipped
    And opponent zone 1 already has a face-up attack monster "Shown" with 1000 atk and 1000 def
    And player 2 spell trap zone 0 has face-up trap "Open Trap"
    And player 2 spell trap zone 1 has face-down trap "Hidden Trap" set on turn 0
    When the active player flips monster in zone 0
    Then select target "Shown" is available
    And select target "Open Trap" is available
    And select target "Hidden Trap" is not available

Scenario: Field.faceDown offers face-down monsters but not face-up ones
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And player 1 zone 0 already has a face-down defense monster "Destroy One On Flip" that destroys one face-down card when flipped
    And opponent zone 1 already has a face-up attack monster "Shown" with 1000 atk and 1000 def
    And opponent zone 2 already has a face-down defense monster "Hidden" with 1000 atk and 1000 def
    When the active player flips monster in zone 0
    Then select target "Hidden" is available
    And select target "Shown" is not available

Scenario: Field.anyOf offers a card matched by several filters once
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And player 1 zone 0 already has a face-down defense monster "Destroy One On Flip" that destroys one face-up or own card when flipped
    And zone 1 already has a face-up attack monster "Own" with 1000 atk and 1000 def
    And opponent zone 1 already has a face-up attack monster "Shown" with 1000 atk and 1000 def
    When the active player flips monster in zone 0
    Then select target actions count is 3
