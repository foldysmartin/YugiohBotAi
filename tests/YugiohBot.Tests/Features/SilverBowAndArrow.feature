Feature: Silver Bow and Arrow

Scenario: Activate from hand equips own face-up Fairy with +300 ATK/DEF
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Fairy monster "Dark Elf" with 2000 atk and 1500 def
    And the active player has spell "Silver Bow and Arrow" in hand
    When the active player activates "Silver Bow and Arrow" from hand
    And the active player equips to "Dark Elf"
    Then "Silver Bow and Arrow" is equipped to "Dark Elf"
    And zone 0 has effective attack 2300 and defense 1800

Scenario: Equip opponent's face-up Fairy
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And opponent zone 1 already has a face-up Fairy monster "Enemy Fairy" with 1500 atk and 1200 def
    And the active player has spell "Silver Bow and Arrow" in hand
    When the active player activates "Silver Bow and Arrow" from hand
    And the active player equips to "Enemy Fairy"
    Then "Silver Bow and Arrow" is equipped to "Enemy Fairy"
    And opponent zone 1 has effective attack 1800 and defense 1500

Scenario: Two Silver Bow and Arrow on same monster stack +600 ATK/DEF
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Fairy monster "Dark Elf" with 2000 atk and 1500 def
    And the active player has spell "Silver Bow and Arrow" in hand
    And the active player has spell "SilverBowAndArrow" in hand
    When the active player activates "Silver Bow and Arrow" from hand
    And the active player equips to "Dark Elf"
    And the active player activates "SilverBowAndArrow" from hand
    And the active player equips to "Dark Elf"
    Then zone 0 has effective attack 2600 and defense 2100

Scenario: Equipped monster leaves field destroys equip
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Fairy monster "Dark Elf" with 2000 atk and 1500 def
    And the active player has spell "Silver Bow and Arrow" in hand
    And the active player activates "Silver Bow and Arrow" from hand
    And the active player equips to "Dark Elf"
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Attacker" with 3000 atk and 1000 def
    And the active player ends their turn
    And it is player 2's turn in Battle Phase on turn 3
    When player 2 attacks with "Attacker" targeting opponent "Dark Elf"
    Then player 1 graveyard top is "Silver Bow and Arrow"
    And player 1 zone 0 is empty

Scenario: Equip destroyed independently removes buff from monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Fairy monster "Dark Elf" with 2000 atk and 1500 def and attack modifier 300 and defense modifier 300
    And player 1 field zone has face-up equip "Silver Bow and Arrow" equipped to "Dark Elf"
    And the active player has field spell "Forest" in hand
    When the active player activates "Forest" from hand
    Then player 1 graveyard top is "Silver Bow and Arrow"
    And zone 0 has effective attack 2000 and defense 1500

Scenario: Set face-down then activate same turn equips
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Fairy monster "Dark Elf" with 2000 atk and 1500 def
    And the active player has spell "Silver Bow and Arrow" in hand
    And the active player sets spell trap "Silver Bow and Arrow" to zone 2
    When the active player activates "Silver Bow and Arrow" from set zone
    And the active player equips to "Dark Elf"
    Then "Silver Bow and Arrow" is equipped to "Dark Elf"
    And zone 0 has effective attack 2300 and defense 1800

Scenario: Activate not available when no face-up Fairy on field
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack beast monster "Wolf" with 1000 atk and 800 def
    And the active player has spell "Silver Bow and Arrow" in hand
    Then Activate is not available for "Silver Bow and Arrow"

Scenario: Always prompts for equip target even with one valid Fairy
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Fairy monster "Dark Elf" with 2000 atk and 1500 def
    And the active player has spell "Silver Bow and Arrow" in hand
    When the active player activates "Silver Bow and Arrow" from hand
    Then pending equip target selection is required

Scenario: Battle uses buffed ATK for damage calculation
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up Fairy monster "Dark Elf" with 2000 atk and 1500 def
    And the active player has spell "Silver Bow and Arrow" in hand
    And the active player activates "Silver Bow and Arrow" from hand
    And the active player equips to "Dark Elf"
    And opponent zone 0 already has a face-up attack monster "Guard" with 1000 atk and 1000 def
    And the active player enters Battle Phase
    When the active player attacks with "Dark Elf" targeting opponent "Guard"
    Then player 2 has 6700 life points
