Feature: Raise Body Heat

Scenario: Activate from hand equips own face-up Dinosaur with +300 ATK/DEF
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dinosaur monster "Megazowler" with 1800 atk and 2000 def
    And the active player has spell "Raise Body Heat" in hand
    When the active player activates "Raise Body Heat" from hand
    And the active player equips to "Megazowler"
    Then "Raise Body Heat" is equipped to "Megazowler"
    And zone 0 has effective attack 2100 and defense 2300

Scenario: Equip opponent's face-up Dinosaur
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And opponent zone 1 already has a face-up Dinosaur monster "Enemy Dino" with 1500 atk and 1200 def
    And the active player has spell "Raise Body Heat" in hand
    When the active player activates "Raise Body Heat" from hand
    And the active player equips to "Enemy Dino"
    Then "Raise Body Heat" is equipped to "Enemy Dino"
    And opponent zone 1 has effective attack 1800 and defense 1500

Scenario: Two Raise Body Heat on same monster stack +600 ATK/DEF
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dinosaur monster "Megazowler" with 1800 atk and 2000 def
    And the active player has spell "Raise Body Heat" in hand
    And the active player has spell "RaiseBodyHeat" in hand
    When the active player activates "Raise Body Heat" from hand
    And the active player equips to "Megazowler"
    And the active player activates "RaiseBodyHeat" from hand
    And the active player equips to "Megazowler"
    Then zone 0 has effective attack 2400 and defense 2600

Scenario: Equipped monster leaves field destroys equip
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dinosaur monster "Megazowler" with 1800 atk and 2000 def
    And the active player has spell "Raise Body Heat" in hand
    And the active player activates "Raise Body Heat" from hand
    And the active player equips to "Megazowler"
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Attacker" with 3000 atk and 1000 def
    And the active player ends their turn
    And it is player 2's turn in Battle Phase on turn 3
    When player 2 attacks with "Attacker" targeting opponent "Megazowler"
    Then player 1 graveyard top is "Raise Body Heat"
    And player 1 zone 0 is empty

Scenario: Equip destroyed independently removes buff from monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dinosaur monster "Megazowler" with 1800 atk and 2000 def and attack modifier 300 and defense modifier 300
    And player 1 field zone has face-up equip "Raise Body Heat" equipped to "Megazowler"
    And the active player has field spell "Forest" in hand
    When the active player activates "Forest" from hand
    Then player 1 graveyard top is "Raise Body Heat"
    And zone 0 has effective attack 1800 and defense 2000

Scenario: Set face-down then activate same turn equips
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dinosaur monster "Megazowler" with 1800 atk and 2000 def
    And the active player has spell "Raise Body Heat" in hand
    And the active player sets spell trap "Raise Body Heat" to zone 2
    When the active player activates "Raise Body Heat" from set zone
    And the active player equips to "Megazowler"
    Then "Raise Body Heat" is equipped to "Megazowler"
    And zone 0 has effective attack 2100 and defense 2300

Scenario: Activate not available when no face-up Dinosaur on field
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack beast monster "Wolf" with 1000 atk and 800 def
    And the active player has spell "Raise Body Heat" in hand
    Then Activate is not available for "Raise Body Heat"

Scenario: Always prompts for equip target even with one valid Dinosaur
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dinosaur monster "Megazowler" with 1800 atk and 2000 def
    And the active player has spell "Raise Body Heat" in hand
    When the active player activates "Raise Body Heat" from hand
    Then pending equip target selection is required

Scenario: Battle uses buffed ATK for damage calculation
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up Dinosaur monster "Megazowler" with 1800 atk and 2000 def
    And the active player has spell "Raise Body Heat" in hand
    And the active player activates "Raise Body Heat" from hand
    And the active player equips to "Megazowler"
    And opponent zone 0 already has a face-up attack monster "Guard" with 1000 atk and 1000 def
    And the active player enters Battle Phase
    When the active player attacks with "Megazowler" targeting opponent "Guard"
    Then player 2 has 6900 life points
