Feature: Shield & Sword

Scenario: Activating swaps printed ATK and DEF on all face-up monsters on both sides
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Judge Man" with 2200 atk and 1500 def
    And opponent zone 0 already has a face-up attack monster "Skull Servant" with 300 atk and 200 def
    And the active player has spell "Shield & Sword" in hand
    When the active player activates "Shield & Sword" from hand
    Then zone 0 has effective attack 1500 and defense 2200
    And opponent zone 0 has effective attack 200 and defense 300

Scenario: Face-down monsters at activation are not affected
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-down defense monster "Skull Servant" with 300 atk and 200 def
    And the active player has spell "Shield & Sword" in hand
    When the active player activates "Shield & Sword" from hand
    And the active player flips monster in zone 0
    Then zone 0 has effective attack 300 and defense 200

Scenario: Monsters summoned after activation are not affected
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 is empty
    And the active player has spell "Shield & Sword" in hand
    When the active player activates "Shield & Sword" from hand
    And the active player has dinosaur monster "Rex" with 1000 atk and 800 def in hand
    When the active player normal summons "Rex" to zone 0
    Then zone 0 has effective attack 1000 and defense 800

Scenario: Activating with no face-up monsters still sends the spell to the graveyard
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-down defense monster "Skull Servant" with 300 atk and 200 def
    And the active player has spell "Shield & Sword" in hand
    When the active player activates "Shield & Sword" from hand
    Then player 1 graveyard top is "Shield & Sword"

Scenario: Modifications revert when the turn ends
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Judge Man" with 2200 atk and 1500 def
    And the active player has spell "Shield & Sword" in hand
    When the active player activates "Shield & Sword" from hand
    Then zone 0 has effective attack 1500 and defense 2200
    When the active player ends their turn
    Then opponent zone 0 has effective attack 2200 and defense 1500

Scenario: Active Wasteland buffs apply after the swap
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up Dinosaur monster "Rex" with 1000 atk and 800 def
    And Wasteland is active
    And the active player has spell "Shield & Sword" in hand
    When the active player activates "Shield & Sword" from hand
    Then zone 0 has effective attack 1000 and defense 1200

Scenario: Battle damage uses swapped attack values
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Judge Man" with 2200 atk and 1500 def
    And the active player has spell "Shield & Sword" in hand
    When the active player activates "Shield & Sword" from hand
    And the active player enters Battle Phase
    And the active player attacks with "Judge Man" directly
    Then player 2 has 6500 life points

Scenario: Activate from set spell/trap zone
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Judge Man" with 2200 atk and 1500 def
    And the active player has spell "Shield & Sword" in hand
    And the active player sets spell trap "Shield & Sword" to zone 2
    When the active player activates "Shield & Sword" from set zone
    Then player 1 graveyard top is "Shield & Sword"
    And zone 0 has effective attack 1500 and defense 2200
