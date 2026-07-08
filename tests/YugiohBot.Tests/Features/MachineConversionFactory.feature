Feature: Machine Conversion Factory

Scenario: Activate from hand equips own face-up Machine with +300 ATK/DEF
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Machine monster "Pendulum Machine" with 1750 atk and 2000 def
    And the active player has spell "Machine Conversion Factory" in hand
    When the active player activates "Machine Conversion Factory" from hand
    And the active player equips to "Pendulum Machine"
    Then "Machine Conversion Factory" is equipped to "Pendulum Machine"
    And zone 0 has effective attack 2050 and defense 2300

Scenario: Equip opponent's face-up Machine
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And opponent zone 1 already has a face-up Machine monster "Enemy Machine" with 1500 atk and 1200 def
    And the active player has spell "Machine Conversion Factory" in hand
    When the active player activates "Machine Conversion Factory" from hand
    And the active player equips to "Enemy Machine"
    Then "Machine Conversion Factory" is equipped to "Enemy Machine"
    And opponent zone 1 has effective attack 1800 and defense 1500

Scenario: Two Factories on same monster stack +600 ATK/DEF
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Machine monster "Pendulum Machine" with 1750 atk and 2000 def
    And the active player has spell "Machine Conversion Factory" in hand
    And the active player has spell "MachineConversionFactory" in hand
    When the active player activates "Machine Conversion Factory" from hand
    And the active player equips to "Pendulum Machine"
    And the active player activates "MachineConversionFactory" from hand
    And the active player equips to "Pendulum Machine"
    Then zone 0 has effective attack 2350 and defense 2600

Scenario: Equipped monster leaves field destroys equip
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Machine monster "Pendulum Machine" with 1750 atk and 2000 def
    And the active player has spell "Machine Conversion Factory" in hand
    And the active player activates "Machine Conversion Factory" from hand
    And the active player equips to "Pendulum Machine"
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Attacker" with 3000 atk and 1000 def
    And the active player ends their turn
    And it is player 2's turn in Battle Phase on turn 3
    When player 2 attacks with "Attacker" targeting opponent "Pendulum Machine"
    Then player 1 graveyard top is "Machine Conversion Factory"
    And player 1 zone 0 is empty

Scenario: Equip destroyed independently removes buff from monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Machine monster "Pendulum Machine" with 1750 atk and 2000 def and attack modifier 300 and defense modifier 300
    And player 1 field zone has face-up equip "Machine Conversion Factory" equipped to "Pendulum Machine"
    And the active player has field spell "Forest" in hand
    When the active player activates "Forest" from hand
    Then player 1 graveyard top is "Machine Conversion Factory"
    And zone 0 has effective attack 1750 and defense 2000

Scenario: Set face-down then activate same turn equips
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Machine monster "Pendulum Machine" with 1750 atk and 2000 def
    And the active player has spell "Machine Conversion Factory" in hand
    And the active player sets spell trap "Machine Conversion Factory" to zone 2
    When the active player activates "Machine Conversion Factory" from set zone
    And the active player equips to "Pendulum Machine"
    Then "Machine Conversion Factory" is equipped to "Pendulum Machine"
    And zone 0 has effective attack 2050 and defense 2300

Scenario: Activate not available when no face-up Machine on field
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack beast monster "Wolf" with 1000 atk and 800 def
    And the active player has spell "Machine Conversion Factory" in hand
    Then Activate is not available for "Machine Conversion Factory"

Scenario: Always prompts for equip target even with one valid Machine
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Machine monster "Pendulum Machine" with 1750 atk and 2000 def
    And the active player has spell "Machine Conversion Factory" in hand
    When the active player activates "Machine Conversion Factory" from hand
    Then pending equip target selection is required

Scenario: Battle uses buffed ATK for damage calculation
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up Machine monster "Pendulum Machine" with 1750 atk and 2000 def
    And the active player has spell "Machine Conversion Factory" in hand
    And the active player activates "Machine Conversion Factory" from hand
    And the active player equips to "Pendulum Machine"
    And opponent zone 0 already has a face-up attack monster "Guard" with 1000 atk and 1000 def
    And the active player enters Battle Phase
    When the active player attacks with "Pendulum Machine" targeting opponent "Guard"
    Then player 2 has 6950 life points
