Feature: Self Returner flip return

Scenario: Flip Summon with only itself face-up returns to hand
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense self-returner monster "Self Returner"
    When the active player flips monster in zone 0
    Then resolving card is "Self Returner"
    When the active player selects target "Self Returner"
    Then zone 0 is empty
    And player 1 has "Self Returner" in hand
    And resolving card is none
    And the chain is empty
    And no pending resolution is open
