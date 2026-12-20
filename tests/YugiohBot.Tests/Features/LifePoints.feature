Feature: Life Points

Scenario: Both players start with 8000 life points
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    Then player 1 has 8000 life points
    And player 2 has 8000 life points

Scenario: Lethal mid-battle ends game without turn change
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And player 2 life points are 4000
    And zone 0 already has a face-up attack monster "Dragon" with 8000 atk and 2000 def
    And the active player enters Battle Phase
    And the active player attacks with "Dragon" directly
    Then the game is over with player 1 winning by life points
    And the active player is player 1
    And turn number is 3
    And the phase is Battle Phase
    And no actions are available
    And EnterMainPhase2 is not available
    And available actions do not include Pass

Scenario: Negative life points stored on overkill
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And player 2 life points are 500
    And zone 0 already has a face-up attack monster "Dragon" with 800 atk and 2000 def
    And the active player enters Battle Phase
    And the active player attacks with "Dragon" directly
    Then player 2 has -300 life points
    And the game is over with player 1 winning by life points
    And no actions are available
    And EnterMainPhase2 is not available

Scenario: Lethal ATK vs ATK ends game without turn change
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And player 2 life points are 500
    And zone 0 already has a face-up attack monster "Dragon" with 2000 atk and 1000 def
    And opponent zone 1 already has a face-up attack monster "Warrior" with 1000 atk and 800 def
    And the active player enters Battle Phase
    And the active player attacks with "Dragon" targeting opponent "Warrior"
    Then the game is over with player 1 winning by life points
    And the active player is player 1
    And turn number is 3
    And the phase is Battle Phase
    And opponent zone 1 is empty
    And no actions are available
    And EnterMainPhase2 is not available
    And available actions do not include Pass

Scenario: When both players are at zero life points the first one is the loser
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 life points are 0
    And player 2 life points are 0
    And the active player ends their turn
    Then the game is over with player 2 winning by life points
