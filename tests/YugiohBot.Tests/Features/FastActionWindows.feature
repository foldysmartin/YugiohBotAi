Feature: Fast Action Windows

Scenario: EnterBattlePhase from Main Phase 1 opens a window with turn player priority
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player enters Battle Phase allowing for fastActions
    Then a fast-action window is open
    And the active player is player 2
    And available actions include Pass
    And EnterEndPhase is not available
    And the phase is Main Phase 1
    And the chain is empty

Scenario: Both Pass on phase-exit window applies the phase change
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player enters Battle Phase allowing for fastActions
    And the active player passes
    And the active player passes
    Then the phase is Battle Phase
    And the active player is player 2
    And no pending resolution is open
    And the chain is empty

Scenario: Ending turn both Pass advances to next player Main Phase 1
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn allowing for fastActions
    Then a fast-action window is open
    And the active player is player 1
    And the phase is Main Phase 1
    When the active player passes
    And the active player passes
    Then the active player is player 2
    And turn number is 2
    And the phase is Main Phase 1
    And no pending resolution is open

Scenario: After Normal Summon opens a window with turn player priority
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And the active player normal summons "Dragon" to zone 0 allowing for fastActions
    Then a fast-action window is open
    And the active player is player 1
    And available actions include Pass
    And EnterEndPhase is not available
    And zone 0 has a face-up attack monster "Dragon"
    And the chain is empty

Scenario: Both Pass after Normal Summon returns to Main Phase actions
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And the active player normal summons "Dragon" to zone 0 allowing for fastActions
    And the active player passes
    And the active player passes
    Then no pending resolution is open
    And available actions include EnterEndPhase
    And the active player is player 1

Scenario: After monster Set opens a window
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And the active player sets "Dragon" to zone 0 allowing for fastActions
    Then a fast-action window is open
    And the active player is player 1
    And zone 0 has a face-down defense monster "Dragon"

Scenario: Both Pass after monster Set returns to Main Phase actions
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And the active player sets "Dragon" to zone 0 allowing for fastActions
    And the active player passes
    And the active player passes
    Then no pending resolution is open
    And available actions include EnterEndPhase

Scenario: After Change Position opens a window
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Dragon"
    And the active player changes position of monster in zone 0 allowing for fastActions
    Then a fast-action window is open
    And the active player is player 1
    And zone 0 has a face-up defense monster "Dragon"

Scenario: Both Pass after Change Position returns to Main Phase actions
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Dragon"
    And the active player changes position of monster in zone 0 allowing for fastActions
    And the active player passes
    And the active player passes
    Then no pending resolution is open
    And available actions include EnterEndPhase

Scenario: After spell Set opens a window
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    And the active player sets spell trap "BlueMedicine" to zone 0 allowing for fastActions
    Then a fast-action window is open
    And the active player is player 1
    And card "BlueMedicine" is face-down in player 1 spell trap zone 0

Scenario: Both Pass after spell Set returns to Main Phase actions
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    And the active player sets spell trap "BlueMedicine" to zone 0 allowing for fastActions
    And the active player passes
    And the active player passes
    Then no pending resolution is open
    And available actions include EnterEndPhase

Scenario: Chain from Normal Summon window does not re-open after resolve
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 1
    And the active player has monster "Dragon" in hand
    And the active player normal summons "Dragon" to zone 0 allowing for fastActions
    Then a fast-action window is open
    When the active player activates "Just Desserts" from set zone allowing for fastActions
    And the active player passes
    And the active player passes
    Then no pending resolution is open
    And available actions include EnterEndPhase
    And the active player is player 2
    And the chain is empty

Scenario: Chain from monster Set window does not re-open after resolve
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 1
    And the active player has monster "Dragon" in hand
    And the active player sets "Dragon" to zone 0 allowing for fastActions
    Then a fast-action window is open
    When the active player activates "Just Desserts" from set zone allowing for fastActions
    And the active player passes
    And the active player passes
    Then no pending resolution is open
    And available actions include EnterEndPhase
    And the active player is player 2
    And the chain is empty

Scenario: Chain from Change Position window does not re-open after resolve
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 1
    And zone 0 already has a face-up attack monster "Dragon"
    And the active player changes position of monster in zone 0 allowing for fastActions
    Then a fast-action window is open
    When the active player activates "Just Desserts" from set zone allowing for fastActions
    And the active player passes
    And the active player passes
    Then no pending resolution is open
    And available actions include EnterEndPhase
    And the active player is player 2
    And the chain is empty
