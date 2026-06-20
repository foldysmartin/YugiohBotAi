Feature: Life Points

Scenario: Both players start with 8000 life points
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    Then player 1 has 8000 life points
    And player 2 has 8000 life points

Scenario: Life points reduced after battle damage
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Dragon" with 2500 atk and 2000 def
    And opponent zone 1 already has a face-up attack monster "Warrior" with 1800 atk and 1500 def
    And the active player enters Battle Phase
    And the active player attacks with monster in zone 0 targeting opponent zone 1
    Then player 2 has 7300 life points
    And player 1 has 8000 life points

Scenario: Lethal mid-battle ends game without turn change
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And player 2 life points are 4000
    And zone 0 already has a face-up attack monster "Dragon" with 8000 atk and 2000 def
    And the active player enters Battle Phase
    And the active player attacks with monster in zone 0 directly
    Then the game is over with player 1 winning by life points
    And the active player is player 1
    And turn number is 3
    And the phase is Battle Phase
    And no actions are available

Scenario: Negative life points stored on overkill
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And player 2 life points are 500
    And zone 0 already has a face-up attack monster "Dragon" with 800 atk and 2000 def
    And the active player enters Battle Phase
    And the active player attacks with monster in zone 0 directly
    Then player 2 has -300 life points
    And the game is over with player 1 winning by life points
