Feature: Wasteland

Scenario: A monster with positive attack modifier deals increased battle damage
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Striker" with 1000 atk and 1000 def and attack modifier 200
    And the active player enters Battle Phase
    And the active player attacks with "Striker" directly
    Then player 2 has 6800 life points
    And zone 0 has a face-up attack monster "Striker"

Scenario: Activating a field spell increases eligible monster attack and defense by 200
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dinosaur monster "Rex" with 1000 atk and 800 def
    And player 1 field zone has face-down field spell "Wasteland"
    When the active player activates "Wasteland" from set zone
    Then zone 0 has effective attack 1200 and defense 1000

Scenario: Activating Wasteland buffs eligible monsters on both sides
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dinosaur monster "Rex" with 1000 atk and 800 def
    And opponent zone 1 already has a face-up attack zombie monster "Ghoul" with 500 atk and 400 def
    And player 1 field zone has face-down field spell "Wasteland"
    When the active player activates "Wasteland" from set zone
    Then zone 0 has effective attack 1200 and defense 1000
    And opponent zone 1 has effective attack 700 and defense 600

Scenario: Activating Wasteland does not buff ineligible monsters
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack beast monster "Wolf" with 1000 atk and 800 def
    And player 1 field zone has face-down field spell "Wasteland"
    When the active player activates "Wasteland" from set zone
    Then zone 0 has effective attack 1000 and defense 800

Scenario: Battle uses Wasteland buffed attack
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up Dinosaur monster "Rex" with 1000 atk and 800 def
    And player 1 field zone has face-down field spell "Wasteland"
    When the active player activates "Wasteland" from set zone
    And opponent zone 0 already has a face-up attack monster "Guard" with 1000 atk and 1000 def
    And the active player enters Battle Phase
    And the active player attacks with "Rex" targeting opponent "Guard"
    Then player 2 has 7800 life points

Scenario: Activate replaces opponent face-up field spell
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dinosaur monster "Rex" with 1000 atk and 800 def
    And player 2 field zone has face-up field spell "OpponentWasteland"
    And the active player has field spell "Wasteland" in hand
    When the active player activates "Wasteland" from hand
    Then player 2 graveyard top is "OpponentWasteland"
    And card "Wasteland" is in player 1 field zone
    And zone 0 has effective attack 1200 and defense 1000

Scenario: Activate replaces own field zone occupant
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dinosaur monster "Rex" with 1000 atk and 800 def
    And player 1 field zone has face-up field spell "OldWasteland"
    And the active player has field spell "Wasteland" in hand
    When the active player activates "Wasteland" from hand
    Then player 1 graveyard top is "OldWasteland"
    And card "Wasteland" is in player 1 field zone
    And zone 0 has effective attack 1200 and defense 1000

Scenario: Activate from set field zone flips in place and buffs
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dinosaur monster "Rex" with 1000 atk and 800 def
    And player 1 field zone has face-down field spell "Wasteland"
    When the active player activates "Wasteland" from set zone
    Then card "Wasteland" is in player 1 field zone
    And zone 0 has effective attack 1200 and defense 1000

Scenario: Destroying Wasteland removes buffs from eligible monsters
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dinosaur monster "Rex" with 1000 atk and 800 def
    And player 1 field zone has face-down field spell "Wasteland"
    And the active player has field spell "ReplacementField" in hand
    When the active player activates "Wasteland" from set zone
    Then zone 0 has effective attack 1200 and defense 1000
    When the active player sets spell trap "ReplacementField"
    Then player 1 graveyard top is "Wasteland"
    And zone 0 has effective attack 1000 and defense 800

Scenario: An eligible monster summoned while Wasteland is active gains 200 attack and defense
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 field zone has face-down field spell "Wasteland"
    And the active player activates "Wasteland" from set zone
    And zone 0 is empty
    And the active player has dinosaur monster "Rex" with 1000 atk and 800 def in hand
    When the active player normal summons "Rex" to zone 0
    Then zone 0 has effective attack 1200 and defense 1000

Scenario: Flip summon while Wasteland is active buffs eligible monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And player 1 field zone has face-down field spell "Wasteland"
    And the active player activates "Wasteland" from set zone
    And zone 0 already has a face-down defense dinosaur monster "Rex" with 1000 atk and 800 def
    When the active player flips monster in zone 0
    Then zone 0 has effective attack 1200 and defense 1000

Scenario: Face-down eligible monsters are buffed on Wasteland activation
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-down defense dinosaur monster "Rex" with 1000 atk and 800 def
    And player 1 field zone has face-down field spell "Wasteland"
    When the active player activates "Wasteland" from set zone
    Then zone 0 has effective attack 1200 and defense 1000

Scenario: An ineligible monster summoned while Wasteland is active does not gain buff
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 field zone has face-up field spell "Wasteland"
    And zone 0 is empty
    And the active player has beast monster "Wolf" with 1000 atk and 800 def in hand
    When the active player normal summons "Wolf" to zone 0
    Then zone 0 has effective attack 1000 and defense 800
