Feature: Moth Evolution

Scenario: Vanilla monsters do not offer SpecialSummon
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And zone 0 is empty
    Then SpecialSummon is not available for "Dragon"
    And available actions include normal summon of "Dragon"

Scenario: Turns since activated is 0 on the activate turn
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" activated on turn 1
    Then "Petit Moth" is matched by hasEquip turnsSinceActivatedAtLeast 0
    And "Petit Moth" is not matched by hasEquip turnsSinceActivatedAtLeast 1

Scenario: Opponent turns do not increment the equip turn count
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" activated on turn 1
    And the active player ends their turn
    Then turn number is 2
    And the active player is player 2
    And "Petit Moth" is matched by hasEquip turnsSinceActivatedAtLeast 0
    And "Petit Moth" is not matched by hasEquip turnsSinceActivatedAtLeast 1

Scenario: Next controller turn increments equip turn count to 1
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" activated on turn 1
    And the active player ends their turn
    And the active player ends their turn
    Then turn number is 3
    And the active player is player 1
    And "Petit Moth" is matched by hasEquip turnsSinceActivatedAtLeast 1
    And "Petit Moth" is not matched by hasEquip turnsSinceActivatedAtLeast 2

Scenario: After two controller turns equip turn count is at least 2
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" activated on turn 1
    And the active player ends their turn
    And the active player ends their turn
    And the active player ends their turn
    And the active player ends their turn
    Then turn number is 5
    And the active player is player 1
    And "Petit Moth" is matched by hasEquip turnsSinceActivatedAtLeast 2
    And "Petit Moth" is not matched by hasEquip turnsSinceActivatedAtLeast 3

Scenario: Missing ActivatedOnTurn is not matched by turnsSinceActivatedAtLeast
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" with no ActivatedOnTurn
    Then "Petit Moth" is not matched by hasEquip turnsSinceActivatedAtLeast 0
