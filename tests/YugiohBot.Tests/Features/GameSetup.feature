Feature: Game Setup

# createGame deals opening hands, runs turn-1 Draw Phase without Drawn, auto-skips empty D1/D2,
# and returns idle Main Phase 1 (no intermediate empty windows).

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
    And the phase is Main Phase 1
    And turn number is 1

Scenario: Game starts in Main Phase 1 on turn 1
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    Then the phase is Main Phase 1
    And turn number is 1
    And the active player is player 1
    And the game is not over
    And available actions include EnterEndPhase

Scenario: Monster zones start empty
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    Then both players have 5 empty monster zones
    And neither player has used normal summon this turn

Scenario: createGame does not modify caller deck lists
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    Then player 1 deck list length is still 10
    And player 2 deck list length is still 10

Scenario: createGame shuffles deck order
    Given player 1 has an ordered deck of 40 distinct catalog cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    Then player 1 in-game deck order differs from the ordered input deck
    And player 1 deck list length is still 40

Scenario: Fixture-added field spell remains activatable
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has field spell "Forest" in hand
    Then available actions include Activate for "Forest"
