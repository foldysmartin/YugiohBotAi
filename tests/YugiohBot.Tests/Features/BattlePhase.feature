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
    And the active player attacks with "Dragon" targeting opponent "Warrior"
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
    And the active player attacks with "Weakling" targeting opponent "Champion"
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
    And the active player attacks with "TwinA" targeting opponent "TwinB"
    Then zone 0 is empty
    And opponent zone 1 is empty
    And the event history does not contain LifePointsLost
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
    And the active player attacks with "Knight" targeting opponent "Wall"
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
    And the active player attacks with "Knight" targeting opponent "Wall"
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
    And the active player attacks with "Knight" targeting opponent "Trap"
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
    And the active player attacks with "Dragon" directly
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
    And the active player attempts to attack with "Dragon" directly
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
    And the active player attacks with "Dragon" targeting opponent "Warrior"
    And the active player attempts to attack with "Dragon" targeting opponent "Guard"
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
    And the active player attempts to attack with "Wall" targeting opponent "Warrior"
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

Scenario: Enter Battle Phase with no fast effects reaches idle Battle Step
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Dragon" with 2500 atk and 2000 def
    And the active player enters Battle Phase
    Then the phase is Battle Phase Battle
    And available actions include EnterMainPhase2
    And available actions do not include Pass

Scenario: Attack with no fast effects returns to idle Battle Step
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Dragon" with 2500 atk and 2000 def
    And opponent zone 1 already has a face-up attack monster "Warrior" with 1800 atk and 1500 def
    And the active player enters Battle Phase
    And the active player attacks with "Dragon" targeting opponent "Warrior"
    Then the phase is Battle Phase Battle
    And opponent zone 1 is empty
    And available actions include EnterMainPhase2
    And available actions do not include Pass

Scenario: Cannot attack own monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Dragon" with 2500 atk and 2000 def
    And zone 1 already has a face-up attack monster "Ally" with 1000 atk and 1000 def
    And opponent zone 0 already has a face-up attack monster "Guard" with 1000 atk and 1000 def
    And the active player enters Battle Phase
    And the active player attempts to attack with "Dragon" targeting own "Ally"
    Then the action fails with CannotAttackOwnMonster

Scenario: Cannot attack non-existent defender
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Dragon" with 2500 atk and 2000 def
    And opponent zone 0 already has a face-up attack monster "Guard" with 1000 atk and 1000 def
    And the active player has monster "Phantom" in hand
    And the active player enters Battle Phase
    And the active player attempts to attack with "Dragon" targeting opponent "Phantom"
    Then the action fails with DefenderNotFound

Scenario: Cannot attack from empty zone
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Dragon" with 2500 atk and 2000 def
    And the active player enters Battle Phase
    And the active player attempts to attack from zone 3
    Then the action fails with ZoneEmpty 3

Scenario: Cannot attack from invalid zone index
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Dragon" with 2500 atk and 2000 def
    And the active player enters Battle Phase
    And the active player attempts to attack from invalid zone 5
    Then the action fails with InvalidZoneIndex 5

Scenario: ATK vs DEF tie damages neither
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Knight" with 2000 atk and 1000 def
    And opponent zone 1 already has a face-up defense monster "Wall" with 500 atk and 2000 def
    And the active player enters Battle Phase
    And the active player attacks with "Knight" targeting opponent "Wall"
    Then opponent zone 1 has a face-up defense monster "Wall"
    And the event history does not contain LifePointsLost
    And player 1 has 8000 life points
    And player 2 has 8000 life points
    And zone 0 has a face-up attack monster "Knight"

Scenario: No actions during damage sub-phase
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Dragon" with 2500 atk and 2000 def
    And opponent zone 1 already has a face-up attack monster "Warrior" with 1800 atk and 1500 def
    And the active player enters Battle Phase
    And the game is in damage phase during attack from zone 0 targeting opponent "Warrior"
    Then no actions are available

Scenario: Cannot enter Main Phase 2 during damage sub-phase
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Dragon" with 2500 atk and 2000 def
    And opponent zone 1 already has a face-up attack monster "Warrior" with 1800 atk and 1500 def
    And the active player enters Battle Phase
    And the game is in damage phase during attack from zone 0 targeting opponent "Warrior"
    And the active player attempts to enter Main Phase 2
    Then the action fails with ActionNotAvailable EnterMainPhase2

Scenario: A battle flip still runs other cards' triggers on the flip before damage calculation
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And it is player 1's turn in Battle Phase on turn 2
    And player 1 zone 0 already has a face-up attack monster "Scout" with 800 atk and 1000 def
    And player 1 zone 1 already has a face-up attack monster "Self-Destruct On Flip" that destroys itself when another card is flipped
    And opponent zone 0 already has a face-down defense monster "Wall" with 500 atk and 2000 def
    When player 1 attacks with "Scout" targeting opponent "Wall"
    Then player 2 zone 0 has a face-up defense monster "Wall"
    And player 1 zone 1 is empty
    And player 1 graveyard top is "Self-Destruct On Flip"

Scenario: Entering Battle Phase does not run card triggers on the phase change
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And player 1 zone 0 already has a face-up attack monster "Self-Destruct On Battle Phase" that destroys itself when the Battle Phase starts
    When the active player enters Battle Phase
    Then the phase is Battle Phase Battle
    And zone 0 has a face-up attack monster "Self-Destruct On Battle Phase"
