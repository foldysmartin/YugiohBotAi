Feature: Original Attack Defense

Scenario: OriginalAttackDefense overrides printed ATK and DEF
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Warrior" with 1000 atk and 800 def
    And zone 0 monster has OriginalAttackDefense 0 and 2000
    Then zone 0 has effective attack 0 and defense 2000

Scenario: Last OriginalAttackDefense wins
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Warrior" with 1000 atk and 800 def
    And zone 0 monster has OriginalAttackDefense 500 and 500
    And zone 0 monster has OriginalAttackDefense 0 and 2000
    Then zone 0 has effective attack 0 and defense 2000

Scenario: SwapAttackAndDefense applies to the original override base
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Warrior" with 1000 atk and 800 def
    And zone 0 monster has OriginalAttackDefense 0 and 2000
    And zone 0 monster has SwapAttackAndDefense
    Then zone 0 has effective attack 2000 and defense 0

Scenario: Numeric increase and decrease apply after the original override
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Warrior" with 1000 atk and 800 def
    And zone 0 monster has OriginalAttackDefense 0 and 2000
    And zone 0 monster has AttackIncrease 400
    And zone 0 monster has DefenseDecrease 200
    Then zone 0 has effective attack 400 and defense 1800

Scenario: Effective stats floor at 0
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Warrior" with 1000 atk and 800 def
    And zone 0 monster has OriginalAttackDefense 100 and 100
    And zone 0 monster has AttackDecrease 500
    Then zone 0 has effective attack 0 and defense 100

Scenario: ModificationRemoved by source clears the override
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Warrior" with 1000 atk and 800 def
    And zone 0 monster has OriginalAttackDefense 0 and 2000
    When modifications from the test source are removed from zone 0
    Then zone 0 has effective attack 1000 and defense 800
