Feature: Moth Evolution

Scenario: Vanilla monsters do not offer SpecialSummon
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And zone 0 is empty
    Then SpecialSummon is not available for "Dragon"
    And available actions include normal summon of "Dragon"
