Feature: Card Data

Scenario: Identical monster stats produce unique card ids
    When two monster cards are created with the same stats
    Then the cards have different ids

Scenario: Monster card info matches provided stats
    Given a monster card "Dragon" with 2000 ATK 1500 DEF level 4
    Then the card info matches "Dragon" 2000 1500 4

Scenario: Monster card offers no actions
    Given a monster card "Dragon" with 2000 ATK 1500 DEF level 4
    Then the card has no available actions

Scenario: Monster card NoOp apply leaves state unchanged
    Given a monster card "Dragon" with 2000 ATK 1500 DEF level 4
    When the card applies NoOp to an empty game state
    Then the game state is unchanged
