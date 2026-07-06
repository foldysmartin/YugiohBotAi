Feature: GameLoop

Scenario: Stub player always picking first legal action finishes the duel
    Given player 1 has a deck of 10 cards for the game loop
    And player 2 has a deck of 10 cards for the game loop
    When a game loop duel starts with player 1 going first
    And the duel is run with a stub player that always picks the first legal action
    Then the duel ends with a winner

Scenario: GameLoop retries when player returns an illegal action
    Given player 1 has a deck of 10 cards for the game loop
    And player 2 has a deck of 10 cards for the game loop
    When a game loop duel starts with player 1 going first
    And the duel is run with a stub player that returns an illegal action once then the first legal action
    Then the duel ends with a winner

Scenario: Random player completes a short duel silently
    Given player 1 has a deck of 10 cards for the game loop
    And player 2 has a deck of 10 cards for the game loop
    When a game loop duel starts with player 1 going first
    And the duel is run with a silent random player with seed 42
    Then the duel ends with a winner

Scenario: Random players finish a duel from random decks
    Given two random decks built from the card pool with seed 12345
    And a game started with a random first player with seed 12345
    When two random players play the duel to completion with seed 12345
    Then the duel ends with a winner

Scenario: RandomPlayer createWithLogger logs at least one action
    Given player 1 has a deck of 10 cards for the game loop
    And player 2 has a deck of 10 cards for the game loop
    When a game loop duel starts with player 1 going first
    And the duel is run with a random player with logger and seed 42
    Then at least one action was logged
