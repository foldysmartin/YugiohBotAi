Feature: Reaper of the Cards flip destroy

Scenario: Flip Summon destroys face-up Trap
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense reaper of the cards monster "Reaper of the Cards"
    And player 2 spell trap zone 0 has face-up trap "Just Desserts"
    When the active player flips monster in zone 0
    Then resolving card is "Reaper of the Cards"
    When the active player selects target "Just Desserts"
    Then player 2 has an empty spell trap zone 0
    And player 2 graveyard top is "Just Desserts"
    And resolving card is none
    And the chain is empty

Scenario: Flip Summon destroys Set Trap
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense reaper of the cards monster "Reaper of the Cards"
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    When the active player flips monster in zone 0
    Then resolving card is "Reaper of the Cards"
    When the active player selects target "Just Desserts"
    Then player 2 has an empty spell trap zone 0
    And player 2 graveyard top is "Just Desserts"
    And resolving card is none
    And the chain is empty

Scenario: Flip Summon Set Spell remains set after resolve
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense reaper of the cards monster "Reaper of the Cards"
    And player 2 spell trap zone 0 has face-down spell "Blue Medicine"
    When the active player flips monster in zone 0
    Then resolving card is "Reaper of the Cards"
    When the active player selects target "Blue Medicine"
    Then card "Blue Medicine" is face-down in player 2 spell trap zone 0
    And player 2 graveyard is empty
    And resolving card is none
    And the chain is empty

Scenario: No legal targets yields no chain
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense reaper of the cards monster "Reaper of the Cards"
    When the active player flips monster in zone 0
    Then no pending resolution is open
    And the chain is empty
    And zone 0 has a face-up attack monster "Reaper of the Cards"

Scenario: Field Zone set is not offered as a target
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense reaper of the cards monster "Reaper of the Cards"
    And player 2 field zone has face-down field spell "Forest"
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    When the active player flips monster in zone 0
    Then resolving card is "Reaper of the Cards"
    And select target "Forest" is not available
    And select target "Just Desserts" is available
    When the active player selects target "Just Desserts"
    Then player 2 has an empty spell trap zone 0
    And card "Forest" is face-down in player 2 field zone
    And resolving card is none

Scenario: Face-up Spell in Spell Trap zone is not offered while Set Trap is
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense reaper of the cards monster "Reaper of the Cards"
    And player 2 spell trap zone 0 has face-up spell "Blue Medicine"
    And player 2 spell trap zone 1 has face-down trap "Just Desserts" set on turn 0
    When the active player flips monster in zone 0
    Then resolving card is "Reaper of the Cards"
    And select target "Blue Medicine" is not available
    And select target "Just Desserts" is available
    When the active player selects target "Just Desserts"
    Then player 2 has an empty spell trap zone 1
    And player 2 graveyard top is "Just Desserts"
    And resolving card is none
    And the chain is empty

Scenario: Selected Set Trap leaves field before resolve fizzles
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense reaper of the cards monster "Reaper of the Cards"
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    And player 2 spell trap zone 1 has face-down test trap "Test Destroy" for monster "Just Desserts" set on turn 0
    When the active player flips monster in zone 0 allowing for fastActions
    Then resolving card is "Reaper of the Cards"
    When the active player selects target "Just Desserts" allowing for fastActions
    Then the chain is not empty
    When the active player activates "Test Destroy" from set zone allowing for fastActions
    And the active player passes
    Then player 2 has an empty spell trap zone 0
    And player 2 graveyard top is "Test Destroy"
    And zone 0 has a face-up attack monster "Reaper of the Cards"
    And the chain is empty
    And no pending resolution is open

Scenario: Battle flip destroys Set Trap without a chain
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And it is player 1's turn in Battle Phase on turn 2
    And player 1 zone 0 already has a face-up attack monster "Scout" with 800 atk and 1000 def
    And opponent zone 0 already has a face-down defense reaper of the cards monster "Reaper of the Cards" with 1380 atk and 1930 def
    And player 2 spell trap zone 1 has face-down trap "Just Desserts" set on turn 0
    When player 1 attacks with "Scout" targeting opponent "Reaper of the Cards"
    Then player 2 zone 0 has a face-up defense monster "Reaper of the Cards"
    And battle flip effect opened after damage calculation
    And resolving card is "Reaper of the Cards"
    And the chain is empty
    When the active player selects target "Just Desserts"
    Then player 2 has an empty spell trap zone 1
    And player 2 graveyard top is "Just Desserts"
    And the chain is empty
    And no pending resolution is open

Scenario: Destroying a Set Trap reveals it before it is destroyed
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense reaper of the cards monster "Reaper of the Cards"
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    When the active player flips monster in zone 0
    And the active player selects target "Just Desserts"
    Then the event history contains Revealed for "Just Desserts"
    And the event history contains Destroyed for "Just Desserts"

Scenario: Destroying a face-up Trap does not reveal it
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense reaper of the cards monster "Reaper of the Cards"
    And player 2 spell trap zone 0 has face-up trap "Just Desserts"
    When the active player flips monster in zone 0
    And the active player selects target "Just Desserts"
    Then the event history does not contain Revealed for "Just Desserts"
    And the event history contains Destroyed for "Just Desserts"

Scenario: A Set Spell chosen as a target is revealed and then hidden again
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense reaper of the cards monster "Reaper of the Cards"
    And player 2 spell trap zone 0 has face-down spell "Blue Medicine"
    When the active player flips monster in zone 0
    And the active player selects target "Blue Medicine"
    Then the event history contains Revealed for "Blue Medicine"
    And the event history contains Unrevealed for "Blue Medicine"
    And the event history does not contain Destroyed for "Blue Medicine"

Scenario: A face-up field spell elsewhere does not change how a Set Trap is revealed
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense reaper of the cards monster "Reaper of the Cards"
    And player 1 field zone has face-up field spell "Forest"
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    When the active player flips monster in zone 0
    And the active player selects target "Just Desserts"
    Then the event history contains Revealed for "Just Desserts"

Scenario: Reaper target selection rejects a card that is not a legal target
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense reaper of the cards monster "Reaper of the Cards"
    And player 2 spell trap zone 0 has face-up spell "Blue Medicine"
    And player 2 spell trap zone 1 has face-down trap "Just Desserts" set on turn 0
    When the active player flips monster in zone 0
    And the active player attempts to select opponent target "Blue Medicine"
    Then the action fails with InvalidSelectTarget
