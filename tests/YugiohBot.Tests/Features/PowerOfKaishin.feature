Feature: Power of Kaishin

Scenario: Activate from hand equips own face-up Aqua with +300 ATK/DEF
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Aqua monster "7 Colored Fish" with 1800 atk and 800 def
    And the active player has spell "Power of Kaishin" in hand
    When the active player activates "Power of Kaishin" from hand
    And the active player equips to "7 Colored Fish"
    Then "Power of Kaishin" is equipped to "7 Colored Fish"
    And zone 0 has effective attack 2100 and defense 1100

Scenario: Equip opponent's face-up Aqua
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And opponent zone 1 already has a face-up Aqua monster "Enemy Fish" with 1500 atk and 1200 def
    And the active player has spell "Power of Kaishin" in hand
    When the active player activates "Power of Kaishin" from hand
    And the active player equips to "Enemy Fish"
    Then "Power of Kaishin" is equipped to "Enemy Fish"
    And opponent zone 1 has effective attack 1800 and defense 1500

Scenario: Two Kaishin on same monster stack +600 ATK/DEF
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Aqua monster "7 Colored Fish" with 1800 atk and 800 def
    And the active player has spell "Power of Kaishin" in hand
    And the active player has spell "PowerOfKaishin" in hand
    When the active player activates "Power of Kaishin" from hand
    And the active player equips to "7 Colored Fish"
    And the active player activates "PowerOfKaishin" from hand
    And the active player equips to "7 Colored Fish"
    Then zone 0 has effective attack 2400 and defense 1400

Scenario: Equipped monster leaves field destroys equip
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Aqua monster "7 Colored Fish" with 1800 atk and 800 def
    And the active player has spell "Power of Kaishin" in hand
    And the active player activates "Power of Kaishin" from hand
    And the active player equips to "7 Colored Fish"
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Attacker" with 3000 atk and 1000 def
    And the active player ends their turn
    And it is player 2's turn in Battle Phase on turn 3
    When player 2 attacks with "Attacker" targeting opponent "7 Colored Fish"
    Then player 1 graveyard top is "Power of Kaishin"
    And player 1 zone 0 is empty

Scenario: Equip destroyed independently removes buff from monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Aqua monster "7 Colored Fish" with 1800 atk and 800 def and attack modifier 300 and defense modifier 300
    And player 1 field zone has face-up equip "Power of Kaishin" equipped to "7 Colored Fish"
    And the active player has field spell "Forest" in hand
    When the active player activates "Forest" from hand
    Then player 1 graveyard top is "Power of Kaishin"
    And zone 0 has effective attack 1800 and defense 800

Scenario: Set face-down then activate same turn equips
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Aqua monster "7 Colored Fish" with 1800 atk and 800 def
    And the active player has spell "Power of Kaishin" in hand
    And the active player sets spell trap "Power of Kaishin" to zone 2
    When the active player activates "Power of Kaishin" from set zone
    And the active player equips to "7 Colored Fish"
    Then "Power of Kaishin" is equipped to "7 Colored Fish"
    And zone 0 has effective attack 2100 and defense 1100

Scenario: Activate not available when no face-up Aqua on field
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack beast monster "Wolf" with 1000 atk and 800 def
    And the active player has spell "Power of Kaishin" in hand
    Then Activate is not available for "Power of Kaishin"

Scenario: Always prompts for equip target even with one valid Aqua
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Aqua monster "7 Colored Fish" with 1800 atk and 800 def
    And the active player has spell "Power of Kaishin" in hand
    When the active player activates "Power of Kaishin" from hand
    Then pending equip target selection is required

Scenario: Battle uses buffed ATK for damage calculation
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up Aqua monster "7 Colored Fish" with 1800 atk and 800 def
    And the active player has spell "Power of Kaishin" in hand
    And the active player activates "Power of Kaishin" from hand
    And the active player equips to "7 Colored Fish"
    And opponent zone 0 already has a face-up attack monster "Guard" with 1000 atk and 1000 def
    And the active player enters Battle Phase
    When the active player attacks with "7 Colored Fish" targeting opponent "Guard"
    Then player 2 has 6900 life points
