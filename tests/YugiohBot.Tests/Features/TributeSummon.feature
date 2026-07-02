Feature: Tribute Summon and Set
    Level-based tribute costs for normal summon and set from hand.

    Scenario: Level 6 summon with no tributes fails WrongCount
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And the active player attempts to tribute summon "Behemoth" to zone 0 with no tributes
        Then the action fails with TributeError WrongCount 1 0

    Scenario: Level 4 summon with unnecessary tribute fails WrongCount
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 4 monster "Soldier" in hand
        And zone 0 already has a face-up attack monster "Tribute"
        And the active player attempts to tribute summon "Soldier" to zone 1 tributing "Tribute"
        Then the action fails with TributeError WrongCount 0 1

    Scenario: Level 6 summon with two tributes fails WrongCount
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And zone 0 already has a face-up attack monster "TributeA"
        And zone 1 already has a face-up attack monster "TributeB"
        And the active player attempts to tribute summon "Behemoth" to zone 2 tributing "TributeA, TributeB"
        Then the action fails with TributeError WrongCount 1 2

    Scenario: Opponent monster cannot be tributed
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And opponent zone 0 already has a face-up attack monster "Enemy" with 1000 atk and 1000 def
        And the active player attempts to tribute summon "Behemoth" to zone 0 tributing "Enemy"
        Then the action fails with TributeError OpponentMonster "Enemy"

    Scenario: Hand card cannot be tributed
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And the active player attempts to tribute summon "Behemoth" to zone 0 tributing "Behemoth"
        Then the action fails with TributeError CardInHand "Behemoth"

    Scenario: Duplicate tribute ID fails
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 7 monster "Titan" in hand
        And zone 0 already has a face-up attack monster "Tribute"
        And the active player attempts to tribute summon "Titan" to zone 1 tributing "Tribute, Tribute"
        Then the action fails with TributeError Duplicate "Tribute"

    Scenario: Unknown tribute card fails CardNotFound
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And zone 0 already has a face-up attack monster "Tribute"
        And the active player attempts to tribute summon "Behemoth" to zone 1 with unknown tribute card
        Then the action fails with TributeError CardNotFound

    Scenario: Destination occupied by non-tribute monster fails ZoneOccupied
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And zone 0 already has a face-up attack monster "Tribute"
        And zone 1 already has a face-up attack monster "Blocker"
        And the active player attempts to tribute summon "Behemoth" to zone 1 tributing "Tribute"
        Then the action fails with ZoneOccupied 1

    Scenario: Second tribute summon same turn fails NormalSummonAlreadyUsed
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And the active player has monster "Goblin" in hand
        And zone 0 already has a face-up attack monster "Tribute"
        And the active player normal summons "Goblin" to zone 1
        And the active player attempts to tribute summon "Behemoth" to zone 2 tributing "Tribute"
        Then the action fails with NormalSummonAlreadyUsed

    Scenario: Tribute summon level 6 with one face-up tribute
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And zone 0 already has a face-up attack monster "Soldier"
        And the active player tribute summons "Behemoth" to zone 1 tributing "Soldier"
        Then zone 1 has a face-up attack monster "Behemoth"
        And player 1 graveyard top is "Soldier"
        And the active player has used normal summon this turn

    Scenario: Tribute set level 6 with one face-down tribute
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And zone 0 already has a face-down defense monster "Soldier"
        And the active player tribute sets "Behemoth" to zone 1 tributing "Soldier"
        Then zone 1 has a face-down defense monster "Behemoth"
        And player 1 graveyard top is "Soldier"
        And the active player has used normal summon this turn

    Scenario: Tribute summon into tribute zone
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And zone 0 already has a face-up attack monster "Soldier"
        And the active player tribute summons "Behemoth" to zone 0 tributing "Soldier"
        Then zone 0 has a face-up attack monster "Behemoth"
        And player 1 graveyard top is "Soldier"
        And the active player has used normal summon this turn

    Scenario: Level 4 summon without tribute still works
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 4 monster "Soldier" in hand
        And the active player normal summons "Soldier" to zone 0
        Then zone 0 has a face-up attack monster "Soldier"
        And the active player has used normal summon this turn

    Scenario: Flip summon after tribute set requires no tribute
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And zone 0 already has a face-down defense monster "Soldier"
        And the active player tribute sets "Behemoth" to zone 1 tributing "Soldier"
        And the active player ends their turn
        And the active player ends their turn
        And the active player flips monster in zone 1
        Then zone 1 has a face-up attack monster "Behemoth"

    Scenario: Level 7 tribute summon with two tributes
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 7 monster "Titan" in hand
        And zone 0 already has a face-up attack monster "TributeA"
        And zone 1 already has a face-up attack monster "TributeB"
        And the active player tribute summons "Titan" to zone 2 tributing "TributeA, TributeB"
        Then zone 2 has a face-up attack monster "Titan"
        And player 1 graveyard top is "TributeB"
        And the active player has used normal summon this turn

    Scenario: Level 6 in hand with one field monster lists tribute actions
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And zone 0 already has a face-up attack monster "Soldier"
        Then available actions include tribute summon of "Behemoth" to zone 0 tributing "Soldier"
        And available actions include tribute set of "Behemoth" to zone 1 tributing "Soldier"

    Scenario: Level 7 in hand with one field monster has no summon or set actions
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 7 monster "Titan" in hand
        And zone 0 already has a face-up attack monster "Soldier"
        Then no tribute summon or set actions for "Titan"

    Scenario: Level 6 in hand with no field monsters has no summon or set actions
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        Then no tribute summon or set actions for "Behemoth"

    Scenario: After normal summon used level 6 has no tribute actions
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And the active player has monster "Goblin" in hand
        And zone 0 already has a face-up attack monster "Soldier"
        And the active player normal summons "Goblin" to zone 1
        Then no tribute summon or set actions for "Behemoth"
