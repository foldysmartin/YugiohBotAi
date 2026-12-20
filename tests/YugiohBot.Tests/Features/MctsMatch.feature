Feature: MctsMatch

Scenario: two random agents finish a seeded match
    Given two random decks for a match with seed 7
    When a match is played with random agents, match seed 7 and player 1 going first
    Then the match has a winner and the final state is game over

Scenario: the same setup produces the same winner and event history
    Given two random decks for a match with seed 7
    When a match is played with random agents, match seed 7 and player 1 going first
    And the same match is played again
    Then both matches have the same winner and the same event history

Scenario: a setup failure is returned as an error
    Given player 1 has a deck of 2 cards for a match
    And player 2 has a deck of 10 cards for a match
    When a match is played with random agents, match seed 1 and player 1 going first
    Then the match setup fails with a deck too small error for player 1

Scenario: an agent returning an illegal action fails the match
    Given player 1 has a deck of 10 cards for a match
    And player 2 has a deck of 10 cards for a match
    When a match is played with an agent that returns an illegal action
    Then the match fails naming the action and the legal list

Scenario: a seeded MCTS match ends with a winner
    Given two random decks of 12 cards for a match with seed 7
    When a match is played with a searching agent as player 1 against a random agent, match seed 7
    Then the match has a winner and the final state is game over

Scenario: the same seed produces the same winner and event history
    Given two random decks of 12 cards for a match with seed 7
    When a match is played with a searching agent as player 1 against a random agent, match seed 7
    And the same match is played again
    Then both matches have the same winner and the same event history

Scenario: the default search budget
    Then the default search config has 1000 iterations per decision, 4 worlds and seed 42

Scenario: a searching agent falls back to the first listed action when every sampled world fails
    Given two random decks of 12 cards for a match with seed 7
    When a searching agent is asked to choose between an action no world can apply and the real legal actions
    Then it returns the action no world can apply
