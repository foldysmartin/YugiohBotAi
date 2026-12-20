Feature: Sword of Dark Destruction

Scenario: Activate from hand equips own face-up Dark monster with +400 ATK and -200 DEF
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dark monster "Skull Servant" with 300 atk and 200 def
    And the active player has spell "Sword of Dark Destruction" in hand
    When the active player activates "Sword of Dark Destruction" from hand
    And the active player equips to "Skull Servant"
    Then "Sword of Dark Destruction" is equipped to "Skull Servant"
    And zone 0 has effective attack 700 and defense 0

Scenario: Equip opponent's face-up Dark monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And opponent zone 1 already has a face-up Dark monster "Enemy Dark" with 500 atk and 400 def
    And the active player has spell "Sword of Dark Destruction" in hand
    When the active player activates "Sword of Dark Destruction" from hand
    And the active player equips to "Enemy Dark"
    Then "Sword of Dark Destruction" is equipped to "Enemy Dark"
    And opponent zone 1 has effective attack 900 and defense 200

Scenario: Two Swords on same monster stack +800 ATK and -400 DEF
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dark monster "Skull Servant" with 300 atk and 200 def
    And the active player has spell "Sword of Dark Destruction" in hand
    And the active player has spell "SwordOfDarkDestruction" in hand
    When the active player activates "Sword of Dark Destruction" from hand
    And the active player equips to "Skull Servant"
    And the active player activates "SwordOfDarkDestruction" from hand
    And the active player equips to "Skull Servant"
    Then zone 0 has effective attack 1100 and defense 0

Scenario: Equipped monster leaves field destroys equip
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dark monster "Skull Servant" with 300 atk and 200 def
    And the active player has spell "Sword of Dark Destruction" in hand
    And the active player activates "Sword of Dark Destruction" from hand
    And the active player equips to "Skull Servant"
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Attacker" with 3000 atk and 1000 def
    And the active player ends their turn
    And it is player 2's turn in Battle Phase on turn 3
    When player 2 attacks with "Attacker" targeting opponent "Skull Servant"
    Then player 1 graveyard top is "Sword of Dark Destruction"
    And player 1 zone 0 is empty

Scenario: Equip destroyed independently removes buff from monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dark monster "Skull Servant" with 300 atk and 200 def and attack modifier 400 and defense modifier -200
    And player 1 field zone has face-up equip "Sword of Dark Destruction" equipped to "Skull Servant"
    And the active player has field spell "Forest" in hand
    When the active player activates "Forest" from hand
    Then player 1 graveyard top is "Sword of Dark Destruction"
    And zone 0 has effective attack 300 and defense 200

Scenario: Set face-down then activate same turn equips
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dark monster "Skull Servant" with 300 atk and 200 def
    And the active player has spell "Sword of Dark Destruction" in hand
    And the active player sets spell trap "Sword of Dark Destruction" to zone 2
    When the active player activates "Sword of Dark Destruction" from set zone
    And the active player equips to "Skull Servant"
    Then "Sword of Dark Destruction" is equipped to "Skull Servant"
    And zone 0 has effective attack 700 and defense 0

Scenario: Activate not available when no face-up Dark monster on field
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack beast monster "Wolf" with 1000 atk and 800 def
    And the active player has spell "Sword of Dark Destruction" in hand
    Then Activate is not available for "Sword of Dark Destruction"

Scenario: Always prompts for equip target even with one valid Dark monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dark monster "Skull Servant" with 300 atk and 200 def
    And the active player has spell "Sword of Dark Destruction" in hand
    When the active player activates "Sword of Dark Destruction" from hand
    Then pending equip target selection is required

Scenario: Battle uses buffed ATK for damage calculation
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up Dark monster "Dark Warrior" with 1300 atk and 800 def
    And the active player has spell "Sword of Dark Destruction" in hand
    And the active player activates "Sword of Dark Destruction" from hand
    And the active player equips to "Dark Warrior"
    And opponent zone 0 already has a face-up attack monster "Guard" with 1000 atk and 1000 def
    And the active player enters Battle Phase
    When the active player attacks with "Dark Warrior" targeting opponent "Guard"
    Then player 2 has 7300 life points

Scenario: Effective defense floors at zero for low defense Dark monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dark monster "Weak Dark" with 1000 atk and 100 def
    And the active player has spell "Sword of Dark Destruction" in hand
    When the active player activates "Sword of Dark Destruction" from hand
    And the active player equips to "Weak Dark"
    Then zone 0 has effective attack 1400 and defense 0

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

Scenario: Destroying a monster the Sword is not equipped to leaves the Sword on the field
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dark monster "Skull Servant" with 300 atk and 200 def
    And zone 1 already has a face-up attack monster "Fighter" with 2000 atk and 1000 def
    And opponent zone 0 already has a face-up attack monster "Victim" with 500 atk and 500 def
    And the active player has spell "Sword of Dark Destruction" in hand
    And the active player activates "Sword of Dark Destruction" from hand
    And the active player equips to "Skull Servant"
    And it is player 1's turn in Battle Phase on turn 3
    When the active player attacks with "Fighter" targeting opponent "Victim"
    Then opponent zone 0 is empty
    And card "Sword of Dark Destruction" is in player 1 spell trap zone 0
    And zone 0 has effective attack 700 and defense 0

Scenario: Tributing a monster the Sword is not equipped to leaves the Sword on the field
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dark monster "Skull Servant" with 300 atk and 200 def
    And zone 1 already has a face-up attack monster "Fodder" with 500 atk and 500 def
    And the active player has spell "Sword of Dark Destruction" in hand
    And the active player has level 5 monster "Big Knight" in hand
    And the active player activates "Sword of Dark Destruction" from hand
    And the active player equips to "Skull Servant"
    When the active player tribute summons "Big Knight" to zone 1 tributing "Fodder"
    Then card "Sword of Dark Destruction" is in player 1 spell trap zone 0
    And zone 0 has effective attack 700 and defense 0
