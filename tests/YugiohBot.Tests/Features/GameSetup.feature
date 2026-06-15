Feature: Game Setup

Scenario: Deals 5 cards to each player from 10-card decks
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    Then player 1 has 5 cards in hand
    And player 1 has 5 cards in deck
    And player 2 has 5 cards in hand
    And player 2 has 5 cards in deck

Scenario: Remainder stays in deck after opening hand
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    Then player 1 has 5 cards in hand
    And player 1 has 5 cards in deck
    And player 2 has 5 cards in hand
    And player 2 has 5 cards in deck

Scenario: Rejects deck with fewer than 5 cards
    Given player 1 has a deck of 4 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    Then the game creation fails with DeckTooSmall

Scenario: First player is configurable
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 2 going first
    Then the active player is player 2
    And the phase is Standby Phase
    And turn number is 1
