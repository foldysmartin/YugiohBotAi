Feature: The Wicked Worm Beast End Phase return

Scenario: Face-up on controller's turn end returns to hand
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack wicked worm beast monster "The Wicked Worm Beast"
    When the active player ends their turn
    Then player 1 zone 0 is empty
    And player 1 has "The Wicked Worm Beast" in hand
    And the chain is empty
    And no pending resolution is open

Scenario: Face-up Defense on controller's turn end returns to hand
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up defense wicked worm beast monster "The Wicked Worm Beast"
    When the active player ends their turn
    Then player 1 zone 0 is empty
    And player 1 has "The Wicked Worm Beast" in hand
    And the chain is empty
    And no pending resolution is open

Scenario: Face-down at controller's turn end stays on field
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense wicked worm beast monster "The Wicked Worm Beast"
    When the active player ends their turn
    Then player 1 zone 0 has a face-down defense monster "The Wicked Worm Beast"
    And the chain is empty
    And no pending resolution is open

Scenario: Opponent's End Phase leaves face-up Worm Beast on field
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And player 1 zone 0 already has a face-up attack wicked worm beast monster "The Wicked Worm Beast"
    When the active player ends their turn
    Then zone 0 has a face-up attack monster "The Wicked Worm Beast"
    And the chain is empty
    And no pending resolution is open

Scenario: The Wicked Worm Beast returns to hand even when other monsters are on the field
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack wicked worm beast monster "The Wicked Worm Beast"
    And zone 1 already has a face-up attack monster "Companion" with 1000 atk and 1000 def
    When the active player ends their turn
    Then player 1 zone 0 is empty
    And player 1 has "The Wicked Worm Beast" in hand
    And opponent zone 1 has a face-up attack monster "Companion"
