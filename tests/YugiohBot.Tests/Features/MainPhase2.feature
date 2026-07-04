Feature: Main Phase 2

Scenario: Enter Main Phase 2 from Battle Phase
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player enters Battle Phase
    And the active player enters Main Phase 2
    Then the phase is Main Phase 2

Scenario: EnterBattlePhase is not available during Main Phase 2
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player enters Battle Phase
    And the active player enters Main Phase 2
    Then EnterBattlePhase is not available

Scenario: End turn from Main Phase 2 advances to next player Main Phase 1
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player enters Battle Phase
    And the active player enters Main Phase 2
    And the active player ends their turn
    Then the active player is player 1
    And turn number is 3
    And the phase is Main Phase 1

Scenario: Normal summon available in Main Phase 2 if unused in Main Phase 1
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player enters Battle Phase
    And the active player enters Main Phase 2
    And the active player has monster "Dragon" in hand
    And zone 0 is empty
    And the active player normal summons "Dragon"
    And the active player selects zone 0
    Then zone 0 has a face-up attack monster "Dragon"
    And the active player has used normal summon this turn

Scenario: Cannot normal summon in Main Phase 2 if already used in Main Phase 1
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player has monster "Dragon" in hand
    And zone 0 is empty
    And the active player normal summons "Dragon"
    And the active player selects zone 0
    And the active player enters Battle Phase
    And the active player enters Main Phase 2
    And the active player has monster "Warrior" in hand
    And zone 1 is empty
    And the active player attempts to normal summon "Warrior"
    Then the action fails with NormalSummonAlreadyUsed
