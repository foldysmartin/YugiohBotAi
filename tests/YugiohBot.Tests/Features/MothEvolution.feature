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

Scenario: Larvae Moth cannot Normal Summon or Set
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And the active player has catalog monster "Larvae Moth" in hand
    Then normal summon of "Larvae Moth" is not available
    And SpecialSummon is not available for "Larvae Moth"

Scenario: Great Moth cannot Normal Summon or Set
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "TributeA" with 1000 atk and 1000 def
    And zone 1 already has a face-up attack monster "TributeB" with 1000 atk and 1000 def
    And the active player has catalog monster "Great Moth" in hand
    Then normal summon of "Great Moth" is not available
    And SpecialSummon is not available for "Great Moth"

Scenario: Perfectly Ultimate Great Moth cannot Normal Summon or Set
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "TributeA" with 1000 atk and 1000 def
    And zone 1 already has a face-up attack monster "TributeB" with 1000 atk and 1000 def
    And the active player has catalog monster "Perfectly Ultimate Great Moth" in hand
    Then normal summon of "Perfectly Ultimate Great Moth" is not available
    And SpecialSummon is not available for "Perfectly Ultimate Great Moth"

Scenario: Larvae SpecialSummon is illegal before two controller turns
    Given player 1 has a deck of 40 cards
    And player 2 has a deck of 40 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" activated on turn 1
    And the active player has catalog monster "Larvae Moth" in hand
    And turns advance until turn 3
    Then the active player is player 1
    And SpecialSummon is not available for "Larvae Moth"

Scenario: Larvae SpecialSummon becomes available at controller-turn count 2
    Given player 1 has a deck of 40 cards
    And player 2 has a deck of 40 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" activated on turn 1
    And the active player has catalog monster "Larvae Moth" in hand
    And turns advance until turn 5
    Then the active player is player 1
    And SpecialSummon is available for "Larvae Moth"

Scenario: Larvae SpecialSummon tributes Petit Moth into face-up attack without using Normal Summon
    Given player 1 has a deck of 40 cards
    And player 2 has a deck of 40 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" activated on turn 1
    And the active player has catalog monster "Larvae Moth" in hand
    And the active player has monster "Dragon" in hand
    And turns advance until turn 5
    When the active player special summons "Larvae Moth"
    Then available actions include tribute of "Petit Moth"
    When the active player tributes "Petit Moth"
    And the active player selects summon position Face-Up Attack
    And the active player selects zone 0
    Then zone 0 has a face-up attack monster "Larvae Moth"
    And player 1 graveyard top is "Cocoon of Evolution"
    And neither player has used normal summon this turn
    And available actions include normal summon of "Dragon"

Scenario: Larvae SpecialSummon can choose Face-Up Defense
    Given player 1 has a deck of 40 cards
    And player 2 has a deck of 40 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" activated on turn 1
    And the active player has catalog monster "Larvae Moth" in hand
    And turns advance until turn 5
    When the active player special summons "Larvae Moth"
    And the active player tributes "Petit Moth"
    And the active player selects summon position Face-Up Defense
    And the active player selects zone 0
    Then zone 0 has a face-up defense monster "Larvae Moth"

Scenario: Great Moth SpecialSummon is illegal before four controller turns
    Given player 1 has a deck of 40 cards
    And player 2 has a deck of 40 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" activated on turn 1
    And the active player has catalog monster "Great Moth" in hand
    And turns advance until turn 7
    Then SpecialSummon is not available for "Great Moth"

Scenario: Great Moth SpecialSummon becomes available at controller-turn count 4
    Given player 1 has a deck of 40 cards
    And player 2 has a deck of 40 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" activated on turn 1
    And the active player has catalog monster "Great Moth" in hand
    And turns advance until turn 9
    Then SpecialSummon is available for "Great Moth"

Scenario: Perfectly Ultimate Great Moth SpecialSummon becomes available at controller-turn count 6
    Given player 1 has a deck of 40 cards
    And player 2 has a deck of 40 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" activated on turn 1
    And the active player has catalog monster "Perfectly Ultimate Great Moth" in hand
    And turns advance until turn 13
    Then SpecialSummon is available for "Perfectly Ultimate Great Moth"

Scenario: At count 6 all three evolution SpecialSummons may be legal concurrently
    Given player 1 has a deck of 40 cards
    And player 2 has a deck of 40 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" activated on turn 1
    And the active player has catalog monster "Larvae Moth" in hand
    And the active player has catalog monster "Great Moth" in hand
    And the active player has catalog monster "Perfectly Ultimate Great Moth" in hand
    And turns advance until turn 13
    Then SpecialSummon is available for "Larvae Moth"
    And SpecialSummon is available for "Great Moth"
    And SpecialSummon is available for "Perfectly Ultimate Great Moth"

Scenario: SpecialSummon tribute offers only filter-eligible Petit Moth
    Given player 1 has a deck of 40 cards
    And player 2 has a deck of 40 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And zone 1 already has a face-up attack monster "Soldier" with 1000 atk and 1000 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" activated on turn 1
    And the active player has catalog monster "Larvae Moth" in hand
    And turns advance until turn 5
    When the active player special summons "Larvae Moth"
    Then available actions include tribute of "Petit Moth"
    And tribute of "Soldier" is not available

Scenario: Special summon tribute selection rejects an ineligible monster
    Given player 1 has a deck of 40 cards
    And player 2 has a deck of 40 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And zone 1 already has a face-up attack monster "Soldier" with 1000 atk and 1000 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" activated on turn 1
    And the active player has catalog monster "Larvae Moth" in hand
    And turns advance until turn 5
    When the active player special summons "Larvae Moth"
    And the active player attempts to select opponent target "Soldier"
    Then the action fails with InvalidSelectTarget

Scenario: Another equip on Petit Moth does not count as Cocoon of Evolution
    Given player 1 has a deck of 40 cards
    And player 2 has a deck of 40 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And player 1 spell trap zone 0 has face-up "Sword of Dark Destruction" equipped to "Petit Moth" activated on turn 1
    And the active player has catalog monster "Larvae Moth" in hand
    And turns advance until turn 5
    Then the active player is player 1
    And SpecialSummon is not available for "Larvae Moth"

Scenario: Larvae SpecialSummon is available with every monster zone full
    Given player 1 has a deck of 40 cards
    And player 2 has a deck of 40 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And zone 1 already has a face-up attack monster "Filler One" with 100 atk and 100 def
    And zone 2 already has a face-up attack monster "Filler Two" with 100 atk and 100 def
    And zone 3 already has a face-up attack monster "Filler Three" with 100 atk and 100 def
    And zone 4 already has a face-up attack monster "Filler Four" with 100 atk and 100 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" activated on turn 1
    And the active player has catalog monster "Larvae Moth" in hand
    And turns advance until turn 5
    When the active player special summons "Larvae Moth"
    And the active player tributes "Petit Moth"
    And the active player selects summon position Face-Up Attack
    Then available actions include select zone 0
    When the active player selects zone 0
    Then zone 0 has a face-up attack monster "Larvae Moth"

Scenario: Equip anyOf matches only monsters carrying one of the named equips
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And zone 1 already has a face-up attack monster "Bystander" with 300 atk and 200 def
    And zone 2 already has a face-up attack monster "Other Moth" with 300 atk and 200 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" with no ActivatedOnTurn
    And player 1 spell trap zone 1 has face-up "Unrelated Equip" equipped to "Bystander" with no ActivatedOnTurn
    And player 1 spell trap zone 2 has face-up "Second Cocoon" equipped to "Other Moth" with no ActivatedOnTurn
    Then "Petit Moth" is matched by hasEquip anyOf equips named "Cocoon of Evolution" or "Second Cocoon"
    And "Other Moth" is matched by hasEquip anyOf equips named "Cocoon of Evolution" or "Second Cocoon"
    And "Bystander" is not matched by hasEquip anyOf equips named "Cocoon of Evolution" or "Second Cocoon"
