Feature: Chain and Pass surface

Scenario: Idle Main Phase has empty chain and no Pass
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    Then the chain is empty
    And available actions do not include Pass
