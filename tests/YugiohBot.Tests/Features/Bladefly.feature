Feature: Bladefly

Scenario: Normal summon Bladefly buffs WIND monsters on both sides
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack wind insect monster "WindAlly" with 1000 atk and 800 def
    And opponent zone 1 already has a face-up attack wind insect monster "WindFoe" with 500 atk and 400 def
    And the active player has bladefly monster "Bladefly" with 600 atk and 350 def in hand
    When the active player normal summons "Bladefly" to zone 2
    Then zone 0 has effective attack 1500 and defense 800
    And opponent zone 1 has effective attack 1000 and defense 400
    And zone 2 has effective attack 1100 and defense 350

Scenario: Normal summon Bladefly debuffs EARTH monsters on both sides
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack earth monster "EarthAlly" with 1000 atk and 800 def
    And opponent zone 1 already has a face-up attack earth monster "EarthFoe" with 500 atk and 400 def
    And the active player has bladefly monster "Bladefly" with 600 atk and 350 def in hand
    When the active player normal summons "Bladefly" to zone 2
    Then zone 0 has effective attack 600 and defense 800
    And opponent zone 1 has effective attack 100 and defense 400
    And zone 2 has effective attack 1100 and defense 350

Scenario: Normal summon Bladefly does not affect ineligible monsters
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack fish monster "Fish" with 1000 atk and 800 def
    And the active player has bladefly monster "Bladefly" with 600 atk and 350 def in hand
    When the active player normal summons "Bladefly" to zone 1
    Then zone 0 has effective attack 1000 and defense 800
    And zone 1 has effective attack 1100 and defense 350

Scenario: Face-down set Bladefly does not apply buff
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack wind insect monster "WindAlly" with 1000 atk and 800 def
    And the active player has bladefly monster "Bladefly" with 600 atk and 350 def in hand
    When the active player sets "Bladefly" to zone 1
    Then zone 0 has effective attack 1000 and defense 800
    And zone 1 has a face-down defense monster "Bladefly"

Scenario: Flip summon Bladefly applies full scan
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack wind insect monster "WindAlly" with 1000 atk and 800 def
    And opponent zone 0 already has a face-down defense bladefly monster "Bladefly" with 600 atk and 350 def
    And the active player ends their turn
    When player 2 flips monster in zone 0
    Then zone 0 has effective attack 1100 and defense 350
    And opponent zone 0 has effective attack 1500 and defense 800

Scenario: Battle flip Bladefly applies full scan
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack wind insect monster "WindAlly" with 1000 atk and 800 def
    And opponent zone 0 already has a face-down defense bladefly monster "Bladefly" with 600 atk and 350 def
    And zone 1 already has a face-up attack monster "Poke" with 200 atk and 100 def
    And the active player ends their turn
    And it is player 1's turn in Battle Phase on turn 2
    When player 1 attacks with "Poke" targeting opponent "Bladefly"
    Then opponent zone 0 has effective attack 1100 and defense 350
    And zone 0 has effective attack 1500 and defense 800

Scenario: WIND monster summoned while Bladefly is active gets buffed
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 1 already has a face-up attack bladefly monster "Bladefly" with 600 atk and 350 def
    And zone 0 is empty
    And the active player has wind insect monster "WindAlly" with 1000 atk and 800 def in hand
    When the active player normal summons "WindAlly" to zone 0
    Then zone 0 has effective attack 1500 and defense 800

Scenario: EARTH monster flip-summoned while Bladefly is active gets debuffed
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has bladefly monster "Bladefly" with 600 atk and 350 def in hand
    When the active player normal summons "Bladefly" to zone 1
    And zone 0 already has a face-down defense earth monster "EarthAlly" with 1000 atk and 800 def
    When the active player flips monster in zone 0
    Then zone 0 has effective attack 600 and defense 800

Scenario: Face-down eligible monster on field when Bladefly summons gets modified
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-down defense wind insect monster "WindAlly" with 1000 atk and 800 def
    And the active player has bladefly monster "Bladefly" with 600 atk and 350 def in hand
    When the active player normal summons "Bladefly" to zone 1
    Then zone 0 has effective attack 1500 and defense 800

Scenario: Monster normal set face-down while Bladefly is active gets modified
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 1 already has a face-up attack bladefly monster "Bladefly" with 600 atk and 350 def
    And zone 0 is empty
    And the active player has earth monster "EarthAlly" with 1000 atk and 800 def in hand
    When the active player sets "EarthAlly" to zone 0
    Then zone 0 has effective attack 600 and defense 800

Scenario: Battle uses Bladefly-buffed attack
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has bladefly monster "Bladefly" with 600 atk and 350 def in hand
    And opponent zone 0 already has a face-up attack fish monster "Guard" with 1000 atk and 1000 def
    When the active player normal summons "Bladefly" to zone 0
    And the active player ends their turn
    And the active player ends their turn
    And the active player enters Battle Phase
    And the active player attacks with "Bladefly" targeting opponent "Guard"
    Then player 2 has 7900 life points

Scenario: Tributing Bladefly removes all modifications
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack wind insect monster "WindAlly" with 1000 atk and 800 def
    And the active player has bladefly monster "Bladefly" with 600 atk and 350 def in hand
    And the active player has level 6 monster "JudgeMan" in hand
    When the active player normal summons "Bladefly" to zone 1
    Then zone 0 has effective attack 1500 and defense 800
    When the active player ends their turn
    And the active player ends their turn
    When the active player tribute summons "JudgeMan" to zone 1 tributing "Bladefly"
    Then zone 0 has effective attack 1000 and defense 800

Scenario: Destroying Bladefly in battle removes all modifications
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack wind insect monster "WindAlly" with 1000 atk and 800 def
    And the active player ends their turn
    And the active player has bladefly monster "Bladefly" with 600 atk and 350 def in hand
    When the active player normal summons "Bladefly" to zone 1
    When the active player ends their turn
    And it is player 1's turn in Battle Phase on turn 3
    When player 1 attacks with "WindAlly" targeting opponent "Bladefly"
    Then opponent zone 1 is empty
    And zone 0 has effective attack 1000 and defense 800

Scenario: Bladefly buffs itself as a WIND monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has bladefly monster "Bladefly" with 600 atk and 350 def in hand
    When the active player normal summons "Bladefly" to zone 0
    Then zone 0 has effective attack 1100 and defense 350
