Feature: Flip Summon Windows

Scenario: Flip Summon without flip effect and no fast effects returns to Main Phase actions
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense monster "Dragon"
    When the active player flips monster in zone 0 allowing for fastActions
    Then no pending resolution is open
    And available actions include EnterEndPhase
    And the active player is player 1
    And available actions do not include Pass
    And the chain is empty
    And zone 0 has a face-up attack monster "Dragon"

Scenario: Flip Summon with flip effect declares CL1 and opponent may respond
    Given player 1 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And player 1 zone 0 already has a face-down defense look-reorder monster "Big Eye"
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    When player 1 flips monster in zone 0 allowing for fastActions
    Then a fast-action window is open
    And the chain is not empty
    And the active player is player 2
    And available actions include Activate for "Just Desserts"
    And available actions include Pass

Scenario: After flip-effect chain resolves the window does not re-open
    Given player 1 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And player 1 zone 0 already has a face-down defense look-reorder monster "Big Eye"
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    When player 1 flips monster in zone 0 allowing for fastActions
    And the active player activates "Just Desserts" from set zone allowing for fastActions
    Then player 1 has 7500 life points
    And player 2 graveyard top is "Just Desserts"
    And the chain is empty
    And resolving card is "Big Eye"
    And only reorder deck actions are available for player 1
    When player 1 reorders deck top to "C", "A", "B", "D", "E"
    Then player 1 deck top from top should be "C", "A", "B", "D", "E", "F"
    And resolving card is none
    And no pending resolution is open
    And available actions include EnterEndPhase

Scenario: Another card's trigger on a Flip Summon resolves at once instead of starting a chain
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense monster "Sleeper"
    And player 1 zone 1 already has a face-up attack monster "Self-Destruct On Flip" that destroys itself when another card is flipped
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    When the active player flips monster in zone 0 allowing for fastActions
    Then player 1 graveyard top is "Self-Destruct On Flip"
    And the chain is empty
