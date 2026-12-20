Feature: Forest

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
    And zone 0 already has a face-up attack beast monster "Wolf" with 1000 atk and 800 def
    And player 1 field zone has face-down field spell "Forest"
    When the active player activates "Forest" from set zone
    Then zone 0 has effective attack 1200 and defense 1000

Scenario: Activating Forest buffs eligible monsters on both sides
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack beast monster "Wolf" with 1000 atk and 800 def
    And opponent zone 1 already has a face-up attack insect monster "Bee" with 500 atk and 400 def
    And player 1 field zone has face-down field spell "Forest"
    When the active player activates "Forest" from set zone
    Then zone 0 has effective attack 1200 and defense 1000
    And opponent zone 1 has effective attack 700 and defense 600

Scenario: Forest buffs eligible monsters in zone order
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack beast monster "Wolf" with 1000 atk and 800 def
    And zone 1 already has a face-up attack beast monster "Fox" with 900 atk and 700 def
    And player 1 field zone has face-down field spell "Forest"
    When the active player activates "Forest" from set zone
    Then the first ModificationApplied for "Wolf" comes before the first ModificationApplied for "Fox"
    And zone 0 has effective attack 1200 and defense 1000
    And zone 1 has effective attack 1100 and defense 900

Scenario: Activating Forest does not buff ineligible monsters
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack zombie monster "Ghoul" with 1000 atk and 800 def
    And player 1 field zone has face-down field spell "Forest"
    When the active player activates "Forest" from set zone
    Then zone 0 has effective attack 1000 and defense 800

Scenario: Battle uses Forest buffed attack
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack beast monster "Wolf" with 1000 atk and 800 def
    And player 1 field zone has face-down field spell "Forest"
    When the active player activates "Forest" from set zone
    And opponent zone 0 already has a face-up attack monster "Guard" with 1000 atk and 1000 def
    And the active player enters Battle Phase
    And the active player attacks with "Wolf" targeting opponent "Guard"
    Then player 2 has 7800 life points

Scenario: Activate replaces opponent face-up field spell
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack beast monster "Wolf" with 1000 atk and 800 def
    And player 2 field zone has face-up field spell "OpponentForest"
    And the active player has field spell "Forest" in hand
    When the active player activates "Forest" from hand
    Then player 2 graveyard top is "OpponentForest"
    And card "Forest" is in player 1 field zone
    And zone 0 has effective attack 1200 and defense 1000

Scenario: Activate replaces own field zone occupant
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack beast monster "Wolf" with 1000 atk and 800 def
    And player 1 field zone has face-up field spell "OldField"
    And the active player has field spell "Forest" in hand
    When the active player activates "Forest" from hand
    Then player 1 graveyard top is "OldField"
    And card "Forest" is in player 1 field zone
    And zone 0 has effective attack 1200 and defense 1000

Scenario: Activate from set field zone flips in place and buffs
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack beast monster "Wolf" with 1000 atk and 800 def
    And player 1 field zone has face-down field spell "Forest"
    When the active player activates "Forest" from set zone
    Then card "Forest" is in player 1 field zone
    And zone 0 has effective attack 1200 and defense 1000

Scenario: Destroying Forest removes buffs from eligible monsters
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack beast monster "Wolf" with 1000 atk and 800 def
    And player 1 field zone has face-down field spell "Forest"
    And the active player has field spell "ReplacementField" in hand
    When the active player activates "Forest" from set zone
    Then zone 0 has effective attack 1200 and defense 1000
    When the active player sets spell trap "ReplacementField"
    Then player 1 graveyard top is "Forest"
    And zone 0 has effective attack 1000 and defense 800

Scenario: An eligible monster summoned while Forest is active gains 200 attack and defense
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 field zone has face-down field spell "Forest"
    And the active player activates "Forest" from set zone
    And zone 0 is empty
    And the active player has beast monster "Wolf" with 1000 atk and 800 def in hand
    When the active player normal summons "Wolf" to zone 0
    Then zone 0 has effective attack 1200 and defense 1000

Scenario: Flip summon while Forest is active buffs eligible monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And player 1 field zone has face-down field spell "Forest"
    And the active player activates "Forest" from set zone
    And zone 0 already has a face-down defense beast monster "Wolf" with 1000 atk and 800 def
    When the active player flips monster in zone 0
    Then zone 0 has effective attack 1200 and defense 1000

Scenario: Face-down eligible monsters are buffed on Forest activation
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-down defense beast monster "Wolf" with 1000 atk and 800 def
    And player 1 field zone has face-down field spell "Forest"
    When the active player activates "Forest" from set zone
    Then zone 0 has effective attack 1200 and defense 1000

Scenario: An ineligible monster summoned while Forest is active does not gain buff
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 field zone has face-up field spell "Forest"
    And zone 0 is empty
    And the active player has zombie monster "Ghoul" with 1000 atk and 800 def in hand
    When the active player normal summons "Ghoul" to zone 0
    Then zone 0 has effective attack 1000 and defense 800

Scenario: Activating a set Forest turns it face-up before the opponent may respond
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 field zone has face-down field spell "Forest"
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    When the active player activates "Forest" from set zone allowing for fastActions
    Then a fast-action window is open
    And the active player is player 2
    And card "Forest" is face-up in player 1 field zone

Scenario: The opponent's face-up Forest buffs a Beast summoned afterwards
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 2 field zone has face-up field spell "Forest"
    And the active player has beast monster "Wolf" with 1000 atk and 800 def in hand
    When the active player normal summons "Wolf" to zone 0
    Then zone 0 has effective attack 1200 and defense 1000
