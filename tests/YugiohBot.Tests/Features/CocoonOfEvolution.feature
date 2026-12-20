Feature: Cocoon of Evolution

Scenario: Activate from hand equips Petit Moth with original 0 ATK and 2000 DEF
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And the active player has Cocoon of Evolution monster "Cocoon of Evolution" in hand
    When the active player activates "Cocoon of Evolution" from hand
    And the active player equips to "Petit Moth"
    Then "Cocoon of Evolution" is equipped to "Petit Moth"
    And "Cocoon of Evolution" ActivatedOnTurn is 1
    And zone 0 has effective attack 0 and defense 2000

Scenario: Forest buff applies on top of Cocoon original override
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack wind insect monster "Petit Moth" with 300 atk and 200 def
    And the active player has Cocoon of Evolution monster "Cocoon of Evolution" in hand
    And the active player has field spell "Forest" in hand
    When the active player activates "Cocoon of Evolution" from hand
    And the active player equips to "Petit Moth"
    And the active player activates "Forest" from hand
    Then zone 0 has effective attack 200 and defense 2200

Scenario: Activate unavailable when no face-up Petit Moth
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack beast monster "Wolf" with 1000 atk and 800 def
    And the active player has Cocoon of Evolution monster "Cocoon of Evolution" in hand
    Then Activate is not available for "Cocoon of Evolution"

Scenario: Activate unavailable when all spell trap zones are full
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And player 1 spell trap zones 0,1,2,3,4 are occupied
    And the active player has Cocoon of Evolution monster "Cocoon of Evolution" in hand
    Then Activate is not available for "Cocoon of Evolution"

Scenario: Normal Summon Cocoon as monster then Activate is not available
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And the active player has Cocoon of Evolution monster "Cocoon of Evolution" in hand
    When the active player normal summons "Cocoon of Evolution" to zone 1
    Then Activate is not available for "Cocoon of Evolution"
    And zone 1 has a face-up attack monster "Cocoon of Evolution"

Scenario: Set Cocoon as monster still works
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has Cocoon of Evolution monster "Cocoon of Evolution" in hand
    When the active player sets "Cocoon of Evolution" to zone 0
    Then zone 0 has a face-down defense monster "Cocoon of Evolution"

Scenario: Destroying equipped Petit Moth destroys Cocoon and removes original override
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And the active player has Cocoon of Evolution monster "Cocoon of Evolution" in hand
    And the active player activates "Cocoon of Evolution" from hand
    And the active player equips to "Petit Moth"
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Attacker" with 3000 atk and 1000 def
    And the active player ends their turn
    And it is player 2's turn in Battle Phase on turn 3
    When player 2 attacks with "Attacker" targeting opponent "Petit Moth"
    Then player 1 graveyard top is "Cocoon of Evolution"
    And player 1 zone 0 is empty

Scenario: Destroying a monster Cocoon is not equipped to leaves Cocoon on the field
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And zone 1 already has a face-up attack monster "Fighter" with 2000 atk and 1000 def
    And opponent zone 0 already has a face-up attack monster "Victim" with 500 atk and 500 def
    And the active player has Cocoon of Evolution monster "Cocoon of Evolution" in hand
    And the active player activates "Cocoon of Evolution" from hand
    And the active player equips to "Petit Moth"
    And it is player 1's turn in Battle Phase on turn 3
    When the active player attacks with "Fighter" targeting opponent "Victim"
    Then opponent zone 0 is empty
    And zone 1 has a face-up attack monster "Fighter"
    And card "Cocoon of Evolution" is in player 1 spell trap zone 0
    And zone 0 has effective attack 0 and defense 2000

Scenario: A second Cocoon cannot be activated when the only Petit Moth already has a Cocoon
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And the active player has Cocoon of Evolution monster "Cocoon of Evolution" in hand
    When the active player activates "Cocoon of Evolution" from hand
    And the active player equips to "Petit Moth"
    And the active player has Cocoon of Evolution monster "Cocoon of Evolution" in hand
    Then Activate is not available for "Cocoon of Evolution"

Scenario: A second Cocoon can only target the Petit Moth without a Cocoon
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And the active player has Cocoon of Evolution monster "Cocoon of Evolution" in hand
    When the active player activates "Cocoon of Evolution" from hand
    And the active player equips to "Petit Moth"
    And zone 1 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And the active player has Cocoon of Evolution monster "Cocoon of Evolution" in hand
    And the active player activates "Cocoon of Evolution" from hand
    Then select target actions count is 1
    And select target "Petit Moth" is available
    When the active player equips to "Petit Moth"
    Then zone 1 has effective attack 0 and defense 2000
