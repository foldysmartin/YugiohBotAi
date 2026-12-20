Feature: Tribute Summon and Set
    Level-based tribute costs for normal summon and set from hand.

    Scenario: Level 6 summon with no tributes has no starter
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        Then normal summon of "Behemoth" is not available

    Scenario: Level 4 summon does not offer tribute step
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 4 monster "Soldier" in hand
        And zone 0 already has a face-up attack monster "Tribute"
        And the active player normal summons "Soldier"
        Then tribute of "Tribute" is not available
        And available actions include select zone 1

    Scenario: Level 6 summon requires only one tribute
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And zone 0 already has a face-up attack monster "TributeA"
        And zone 1 already has a face-up attack monster "TributeB"
        And the active player normal summons "Behemoth"
        And the active player tributes "TributeA"
        Then tribute of "TributeB" is not available
        And available actions include select zone 2

    Scenario: Opponent monster cannot be tributed
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And opponent zone 0 already has a face-up attack monster "Enemy" with 1000 atk and 1000 def
        Then normal summon of "Behemoth" is not available

    Scenario: Hand card cannot be tributed
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And zone 0 already has a face-up attack monster "Soldier"
        And the active player normal summons "Behemoth"
        Then tribute of "Behemoth" is not available

    Scenario: Duplicate tribute not offered after first tribute
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 7 monster "Titan" in hand
        And zone 0 already has a face-up attack monster "TributeA"
        And zone 1 already has a face-up attack monster "TributeB"
        And the active player normal summons "Titan"
        And the active player tributes "TributeA"
        Then tribute of "TributeA" is not available
        And available actions include tribute of "TributeB"

    Scenario: Unknown tribute card not in choices
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And zone 0 already has a face-up attack monster "Tribute"
        And the active player normal summons "Behemoth"
        Then unknown tribute is not available

    Scenario: Destination occupied by non-tribute monster is not selectable
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And zone 0 already has a face-up attack monster "Tribute"
        And zone 1 already has a face-up attack monster "Blocker"
        And the active player normal summons "Behemoth"
        And the active player tributes "Tribute"
        Then select zone 1 is not available
        And available actions include select zone 0

    Scenario: Second tribute summon same turn fails NormalSummonAlreadyUsed
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And the active player has monster "Goblin" in hand
        And zone 0 already has a face-up attack monster "Tribute"
        And the active player normal summons "Goblin"
        And the active player selects zone 1
        And the active player attempts to normal summon "Behemoth"
        Then the action fails with NormalSummonAlreadyUsed

    Scenario: Tribute summon level 6 with one face-up tribute
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And zone 0 already has a face-up attack monster "Soldier"
        And the active player normal summons "Behemoth"
        And the active player tributes "Soldier"
        And the active player selects zone 1
        Then zone 1 has a face-up attack monster "Behemoth"
        And player 1 graveyard top is "Soldier"
        And the active player has used normal summon this turn

    Scenario: Tribute summon level 5 with one tribute
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 5 monster "Beetle" in hand
        And zone 0 already has a face-up attack monster "Soldier"
        And the active player normal summons "Beetle"
        And the active player tributes "Soldier"
        And the active player selects zone 1
        Then zone 1 has a face-up attack monster "Beetle"
        And player 1 graveyard top is "Soldier"
        And the active player has used normal summon this turn

    Scenario: Tribute set level 6 with one face-down tribute
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And zone 0 already has a face-down defense monster "Soldier"
        And the active player sets "Behemoth"
        And the active player tributes "Soldier"
        And the active player selects zone 1
        Then zone 1 has a face-down defense monster "Behemoth"
        And player 1 graveyard top is "Soldier"
        And the active player has used normal summon this turn

    Scenario: Tribute summon into tribute zone
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And zone 0 already has a face-up attack monster "Soldier"
        And the active player normal summons "Behemoth"
        And the active player tributes "Soldier"
        And the active player selects zone 0
        Then zone 0 has a face-up attack monster "Behemoth"
        And player 1 graveyard top is "Soldier"
        And the active player has used normal summon this turn

    Scenario: Level 4 summon without tribute still works
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 4 monster "Soldier" in hand
        And the active player normal summons "Soldier"
        And the active player selects zone 0
        Then zone 0 has a face-up attack monster "Soldier"
        And the active player has used normal summon this turn

    Scenario: Flip summon after tribute set requires no tribute
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And zone 0 already has a face-down defense monster "Soldier"
        And the active player sets "Behemoth"
        And the active player tributes "Soldier"
        And the active player selects zone 1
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
        And the active player normal summons "Titan"
        And the active player tributes "TributeA"
        And the active player tributes "TributeB"
        And the active player selects zone 2
        Then zone 2 has a face-up attack monster "Titan"
        And player 1 graveyard top is "TributeB"
        And the active player has used normal summon this turn

    Scenario: Level 6 in hand with one field monster lists starter and chain choices
        Given player 1 has a deck of 10 cards
        And player 2 has a deck of 10 cards
        When a game is created with player 1 going first
        And the active player has level 6 monster "Behemoth" in hand
        And zone 0 already has a face-up attack monster "Soldier"
        Then available actions include normal summon of "Behemoth"
        And available actions include set monster "Behemoth"
        When the active player normal summons "Behemoth"
        Then available actions include tribute of "Soldier"
        And select zone 0 is not available
        When the active player tributes "Soldier"
        Then available actions include select zone 0
        And available actions include select zone 1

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
        And the active player normal summons "Goblin"
        And the active player selects zone 1
        Then no tribute summon or set actions for "Behemoth"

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
