Feature: Zone row lookups

Scenario: A set trap is activatable even when an earlier set trap in the row is not yet eligible
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zone 0 has face-down trap "Fresh Trap" set on turn 1
    And player 1 spell trap zone 1 has face-down trap "Seasoned Trap" set on turn 0
    Then Activate is available for "Seasoned Trap"
    And Activate is not available for "Fresh Trap"

Scenario: A face-up spell on the field is not offered for activation again
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zone 0 has face-up spell "Blue Medicine"
    Then Activate is not available for "Blue Medicine"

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

Scenario: Equip target selection rejects a face-down monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dark monster "Skull Servant" with 300 atk and 200 def
    And zone 1 already has a face-down defense monster "Hidden" with 500 atk and 500 def
    And the active player has spell "Sword of Dark Destruction" in hand
    When the active player activates "Sword of Dark Destruction" from hand
    And the active player attempts to select opponent target "Hidden"
    Then the action fails with InvalidSelectTarget

Scenario: A level 5 monster can be tribute summoned onto a full field
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Filler0"
    And zone 1 already has a face-up attack monster "Filler1"
    And zone 2 already has a face-up attack monster "Filler2"
    And zone 3 already has a face-up attack monster "Filler3"
    And zone 4 already has a face-up attack monster "Filler4"
    And the active player has catalog monster "Reaper of the Cards" in hand
    Then normal summon of "Reaper of the Cards" is available

Scenario: Special summon tribute selection rejects an ineligible monster
    Given player 1 has a deck of 40 cards
    And player 2 has a deck of 40 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And zone 1 already has a face-up attack monster "Soldier" with 1000 atk and 1000 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" activated on turn 1
    And the active player has catalog monster "Larvae Moth" in hand
    And turns advance until turn 5
    When the active player special summons "Larvae Moth"
    And the active player attempts to select opponent target "Soldier"
    Then the action fails with InvalidSelectTarget

Scenario: The Wicked Worm Beast returns to hand even when other monsters are on the field
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack wicked worm beast monster "The Wicked Worm Beast"
    And zone 1 already has a face-up attack monster "Companion" with 1000 atk and 1000 def
    When the active player ends their turn
    Then player 1 zone 0 is empty
    And player 1 has "The Wicked Worm Beast" in hand
    And opponent zone 1 has a face-up attack monster "Companion"

Scenario: A Trap in hand cannot be Special Summoned
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has trap "Just Desserts" in hand
    Then SpecialSummon is not available for "Just Desserts"

Scenario: Each turn start records Main Phase 1 once
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    Then the event history contains EnterMainPhase1 3 times

Scenario: When both players are at zero life points the first one is the loser
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 life points are 0
    And player 2 life points are 0
    And the active player ends their turn
    Then the game is over with player 2 winning by life points
