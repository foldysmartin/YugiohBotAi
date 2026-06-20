Feature: Battle Phase

Scenario: ATK vs ATK attacker wins
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Dragon" with 2500 atk and 2000 def
    And opponent zone 1 already has a face-up attack monster "Warrior" with 1800 atk and 1500 def
    And the active player enters Battle Phase
    And the active player attacks with monster in zone 0 targeting opponent zone 1
    Then opponent zone 1 is empty
    And player 2 graveyard top is "Warrior"
    And player 2 has 7300 life points
    And zone 0 has a face-up attack monster "Dragon"

Scenario: ATK vs ATK attacker loses
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Weakling" with 1500 atk and 1000 def
    And opponent zone 1 already has a face-up attack monster "Champion" with 2000 atk and 1500 def
    And the active player enters Battle Phase
    And the active player attacks with monster in zone 0 targeting opponent zone 1
    Then zone 0 is empty
    And player 1 graveyard top is "Weakling"
    And player 1 has 7500 life points
    And opponent zone 1 has a face-up attack monster "Champion"

Scenario: ATK vs ATK equal ATK both destroyed
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "TwinA" with 2000 atk and 1500 def
    And opponent zone 1 already has a face-up attack monster "TwinB" with 2000 atk and 1500 def
    And the active player enters Battle Phase
    And the active player attacks with monster in zone 0 targeting opponent zone 1
    Then zone 0 is empty
    And opponent zone 1 is empty
    And player 1 graveyard top is "TwinA"
    And player 2 graveyard top is "TwinB"
    And player 1 has 8000 life points
    And player 2 has 8000 life points

Scenario: ATK vs DEF successful
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Knight" with 2000 atk and 1000 def
    And opponent zone 1 already has a face-up defense monster "Wall" with 500 atk and 1500 def
    And the active player enters Battle Phase
    And the active player attacks with monster in zone 0 targeting opponent zone 1
    Then opponent zone 1 is empty
    And player 2 graveyard top is "Wall"
    And player 1 has 8000 life points
    And player 2 has 8000 life points
    And zone 0 has a face-up attack monster "Knight"

Scenario: ATK vs DEF failed
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Knight" with 1800 atk and 1000 def
    And opponent zone 1 already has a face-up defense monster "Wall" with 500 atk and 2500 def
    And the active player enters Battle Phase
    And the active player attacks with monster in zone 0 targeting opponent zone 1
    Then opponent zone 1 has a face-up defense monster "Wall"
    And player 1 has 7300 life points
    And zone 0 has a face-up attack monster "Knight"

Scenario: Face-down defense flip on attack
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Knight" with 2000 atk and 1000 def
    And opponent zone 2 already has a face-down defense monster "Trap" with 500 atk and 1500 def
    And the active player enters Battle Phase
    And the active player attacks with monster in zone 0 targeting opponent zone 2
    Then opponent zone 2 is empty
    And player 2 graveyard top is "Trap"
    And zone 0 has a face-up attack monster "Knight"

Scenario: Direct attack
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Dragon" with 2500 atk and 2000 def
    And the active player enters Battle Phase
    And the active player attacks with monster in zone 0 directly
    Then player 2 has 5500 life points
    And zone 0 has a face-up attack monster "Dragon"

Scenario: Illegal direct attack
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Dragon" with 2500 atk and 2000 def
    And opponent zone 1 already has a face-up attack monster "Guard" with 1000 atk and 1000 def
    And the active player enters Battle Phase
    And the active player attempts to attack with monster in zone 0 directly
    Then the action fails with DirectAttackNotAllowed

Scenario: Already attacked this turn
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Dragon" with 2500 atk and 2000 def
    And opponent zone 1 already has a face-up attack monster "Warrior" with 1800 atk and 1500 def
    And opponent zone 2 already has a face-up attack monster "Guard" with 1000 atk and 1000 def
    And the active player enters Battle Phase
    And the active player attacks with monster in zone 0 targeting opponent zone 1
    And the active player attempts to attack with monster in zone 0 targeting opponent zone 2
    Then the action fails with MonsterAlreadyAttacked 0

Scenario: Attacker not in attack position
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up defense monster "Wall" with 1000 atk and 2500 def
    And opponent zone 1 already has a face-up attack monster "Warrior" with 1800 atk and 1500 def
    And the active player enters Battle Phase
    And the active player attempts to attack with monster in zone 0 targeting opponent zone 1
    Then the action fails with AttackerNotInAttackPosition 0

Scenario: Optional attacks enter battle and exit without attacking
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Dragon" with 2500 atk and 2000 def
    And the active player enters Battle Phase
    And the active player ends their turn
    Then the active player is player 2
    And turn number is 4
    And the phase is Main Phase 1

Scenario: Optional attacks enter battle enter MP2 without attacking
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Dragon" with 2500 atk and 2000 def
    And the active player enters Battle Phase
    And the active player enters Main Phase 2
    Then the phase is Main Phase 2
    And player 1 has 8000 life points

Scenario: Turn 1 cannot enter Battle Phase
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player attempts to enter Battle Phase
    Then the action fails with BattlePhaseNotAllowedOnTurnOne
