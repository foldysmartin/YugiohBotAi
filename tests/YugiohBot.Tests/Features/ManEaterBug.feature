Feature: Man-Eater Bug flip destroy

Scenario: Flip Summon destroys opponent monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense man-eater bug monster "Man-Eater Bug"
    And opponent zone 1 already has a face-up attack monster "Target" with 1800 atk and 1500 def
    When the active player flips monster in zone 0
    Then resolving card is "Man-Eater Bug"
    When the active player selects target "Target"
    Then opponent zone 1 is empty
    And player 2 graveyard top is "Target"
    And zone 0 has a face-up attack monster "Man-Eater Bug"
    And resolving card is none
    And the chain is empty

Scenario: Battle flip destroys without a chain
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And it is player 1's turn in Battle Phase on turn 2
    And player 1 zone 0 already has a face-up attack monster "Scout" with 800 atk and 1000 def
    And opponent zone 0 already has a face-down defense man-eater bug monster "Man-Eater Bug" with 450 atk and 600 def
    When player 1 attacks with "Scout" targeting opponent "Man-Eater Bug"
    Then player 2 zone 0 has a face-up defense monster "Man-Eater Bug"
    And battle flip effect opened after damage calculation
    And resolving card is "Man-Eater Bug"
    And the chain is empty
    When the active player selects target "Scout"
    Then player 1 zone 0 is empty
    And player 1 graveyard top is "Scout"
    And the chain is empty
    And no pending resolution is open

Scenario: Flipped alone on the field it must target itself
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense man-eater bug monster "Man-Eater Bug"
    When the active player flips monster in zone 0
    Then resolving card is "Man-Eater Bug"
    And the only available actions are select target "Man-Eater Bug"
    When the active player selects target "Man-Eater Bug"
    Then zone 0 is empty
    And player 1 graveyard top is "Man-Eater Bug"
    And resolving card is none
    And the chain is empty

Scenario: Battle flip that is destroyed by battle cannot target itself
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And it is player 1's turn in Battle Phase on turn 2
    And player 1 zone 0 already has a face-up attack monster "Scout" with 800 atk and 1000 def
    And opponent zone 0 already has a face-down defense man-eater bug monster "Man-Eater Bug" with 450 atk and 600 def
    When player 1 attacks with "Scout" targeting opponent "Man-Eater Bug"
    Then resolving card is "Man-Eater Bug"
    And the only available actions are select target "Scout"
    When the active player selects target "Scout"
    Then player 1 zone 0 is empty
    And player 1 graveyard top is "Scout"
    And player 2 zone 0 is empty
    And player 2 graveyard top is "Man-Eater Bug"
    And the chain is empty
    And no pending resolution is open

Scenario: Target leaves field before resolve fizzles
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense man-eater bug monster "Man-Eater Bug"
    And opponent zone 1 already has a face-up attack monster "Target" with 1800 atk and 1500 def
    And player 2 spell trap zone 0 has face-down test trap "Test Destroy" for monster "Target" set on turn 0
    When the active player flips monster in zone 0 allowing for fastActions
    Then resolving card is "Man-Eater Bug"
    When the active player selects target "Target" allowing for fastActions
    Then the chain is not empty
    When the active player activates "Test Destroy" from set zone allowing for fastActions
    Then opponent zone 1 is empty
    And player 2 graveyard top is "Test Destroy"
    And zone 0 has a face-up attack monster "Man-Eater Bug"
    And the chain is empty
    And no pending resolution is open

Scenario: Flip Summon allowing for fastActions opens a response window
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense man-eater bug monster "Man-Eater Bug"
    And opponent zone 1 already has a face-up attack monster "Target" with 1800 atk and 1500 def
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    When the active player flips monster in zone 0 allowing for fastActions
    Then resolving card is "Man-Eater Bug"
    When the active player selects target "Target" allowing for fastActions
    Then a fast-action window is open
    And the chain is not empty
    And the active player is player 2
    And available actions include Activate for "Just Desserts"
    And available actions include Pass

Scenario: A trap that flips Man-Eater Bug face-up outside battle runs its flip effect
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense man-eater bug monster "Man-Eater Bug"
    And opponent zone 1 already has a face-up attack monster "Target" with 1800 atk and 1500 def
    And player 1 spell trap zone 0 has face-down test trap "Test Reveal" for monster "Man-Eater Bug" set on turn 0
    When the active player activates "Test Reveal" from set zone allowing for fastActions
    Then zone 0 has a face-up defense monster "Man-Eater Bug"
    And resolving card is "Man-Eater Bug"
    When the active player selects target "Target"
    Then opponent zone 1 is empty
    And player 2 graveyard top is "Target"

# Test Reveal belongs to player 2 and resolves on player 1's turn. The flipped Man-Eater Bug is
# player 1's, so player 1 chooses its target, not the controller of the link that flipped it.
Scenario: The owner of a Man-Eater Bug flipped by the opponent's chain link chooses its target
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And it is player 1's turn in Main Phase 1 on turn 2
    And zone 0 already has a face-down defense man-eater bug monster "Man-Eater Bug"
    And opponent zone 1 already has a face-up attack monster "Target" with 1800 atk and 1500 def
    And player 2 spell trap zone 0 has face-down test trap "Test Reveal" for monster "Man-Eater Bug" set on turn 0
    And the active player has spell "BlueMedicine" in hand
    When the active player activates "BlueMedicine" from hand allowing for fastActions
    Then the active player is player 2
    When the active player activates "Test Reveal" from set zone allowing for fastActions
    Then player 1 zone 0 has a face-up defense monster "Man-Eater Bug"
    And resolving card is "Man-Eater Bug"
    And the active player is player 1
    When the active player selects target "Target"
    Then player 2 zone 1 is empty
    And player 2 graveyard top is "Target"
    And player 1 has 8400 life points
    And the chain is empty
