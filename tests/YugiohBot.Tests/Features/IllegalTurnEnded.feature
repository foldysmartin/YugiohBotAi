Feature: Illegal TurnEnded triggers
    Post-TurnEnded triggers must resolve as direct event folds only.
    AwaitingInput or chain-opening resolutions fail with IllegalTurnEndedTrigger.

Scenario: TurnEnded trigger that awaits input fails with IllegalTurnEndedTrigger
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack illegal turn-ended monster "Test Illegal TurnEnded"
    When the active player attempts to end their turn
    Then the action fails with IllegalTurnEndedTrigger

Scenario: TurnEnded trigger whose events leave a card waiting for input fails with IllegalTurnEndedTrigger
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-down defense man-eater bug monster "Man-Eater Bug"
    And player 1 zone 1 already has a face-up attack monster "Turn-End Flipper" that flips "Man-Eater Bug" face-up at turn end
    When the active player attempts to end their turn
    Then the action fails with IllegalTurnEndedTrigger
