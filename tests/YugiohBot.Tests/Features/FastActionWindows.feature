Feature: Fast Action Windows

Scenario: EnterBattlePhase with no fast effects applies the phase change immediately
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player enters Battle Phase allowing for fastActions
    Then the phase is Battle Phase
    And the active player is player 2
    And no pending resolution is open
    And available actions do not include Pass
    And the chain is empty

Scenario: EnterBattlePhase with opponent trap opens NTP leave window then Start window then Battle
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And player 1 spell trap zone 0 has face-down trap "Just Desserts" set on turn 1
    And the active player enters Battle Phase allowing for fastActions
    Then a fast-action window is open
    And the active player is player 1
    And available actions include Activate for "Just Desserts"
    And available actions include Pass
    And EnterEndPhase is not available
    And the phase is Main Phase 1
    When the active player passes
    Then a fast-action window is open
    And the active player is player 1
    And the phase is Battle Phase Start
    And available actions include Activate for "Just Desserts"
    When the active player passes
    Then the phase is Battle Phase
    And the active player is player 2
    And no pending resolution is open
    And the chain is empty

Scenario: EnterBattlePhase Activate cancels phase change and returns to Main Phase idle
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And player 1 spell trap zone 0 has face-down trap "Just Desserts" set on turn 1
    And the active player enters Battle Phase allowing for fastActions
    Then a fast-action window is open
    And the phase is Main Phase 1
    When the active player activates "Just Desserts" from set zone allowing for fastActions
    Then player 1 graveyard top is "Just Desserts"
    And the phase is Main Phase 1
    And the active player is player 2
    And no pending resolution is open
    And the chain is empty
    And available actions include EnterBattlePhase
    And available actions do not include Pass

Scenario: Ending turn with no fast effects advances immediately
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn allowing for fastActions
    Then the active player is player 2
    And turn number is 2
    And the phase is Main Phase 1
    And no pending resolution is open
    And available actions do not include Pass

Scenario: Ending turn Pass handoff leave then End and Draw NTP windows before Main Phase 1
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 0
    And the active player ends their turn allowing for fastActions
    Then a fast-action window is open
    And the active player is player 2
    And available actions include Activate for "Just Desserts"
    And the phase is Main Phase 1
    When the active player passes
    Then a fast-action window is open
    And the active player is player 2
    And the phase is End Phase
    And turn number is 1
    And available actions include Activate for "Just Desserts"
    When the active player passes
    Then a fast-action window is open
    And the active player is player 2
    And the phase is Draw Phase
    And turn number is 2
    And available actions include Activate for "Just Desserts"
    When the active player passes
    Then the active player is player 2
    And turn number is 2
    And the phase is Main Phase 1
    And no pending resolution is open

Scenario: After Normal Summon with no fast effects returns to Main Phase actions
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And the active player normal summons "Dragon" to zone 0 allowing for fastActions
    Then no pending resolution is open
    And available actions include EnterEndPhase
    And the active player is player 1
    And zone 0 has a face-up attack monster "Dragon"
    And the chain is empty

Scenario: After Normal Summon opponent trap opens NTP window after TP auto-skip
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And player 1 spell trap zone 0 has face-down trap "Just Desserts" set on turn 1
    And the active player has monster "Dragon" in hand
    And the active player normal summons "Dragon" to zone 0 allowing for fastActions
    Then a fast-action window is open
    And the active player is player 1
    And available actions include Activate for "Just Desserts"
    And available actions include Pass
    And opponent zone 0 has a face-up attack monster "Dragon"
    And the chain is empty

Scenario: One Pass from NTP after Normal Summon returns to Main Phase actions
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And player 1 spell trap zone 0 has face-down trap "Just Desserts" set on turn 1
    And the active player has monster "Dragon" in hand
    And the active player normal summons "Dragon" to zone 0 allowing for fastActions
    And the active player passes
    Then no pending resolution is open
    And available actions include EnterEndPhase
    And the active player is player 2

Scenario: After monster Set with no fast effects returns to Main Phase actions
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And the active player sets "Dragon" to zone 0 allowing for fastActions
    Then no pending resolution is open
    And available actions include EnterEndPhase
    And zone 0 has a face-down defense monster "Dragon"

Scenario: After Change Position with no fast effects returns to Main Phase actions
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Dragon"
    And the active player changes position of monster in zone 0 allowing for fastActions
    Then no pending resolution is open
    And available actions include EnterEndPhase
    And zone 0 has a face-up defense monster "Dragon"

Scenario: After spell Set with no fast effects returns to Main Phase actions
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has spell "BlueMedicine" in hand
    And the active player sets spell trap "BlueMedicine" to zone 0 allowing for fastActions
    Then no pending resolution is open
    And available actions include EnterEndPhase
    And card "BlueMedicine" is face-down in player 1 spell trap zone 0

Scenario: Chain from Normal Summon window does not re-open after resolve
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And player 2 spell trap zone 0 has face-down trap "Just Desserts" set on turn 1
    And the active player has monster "Dragon" in hand
    And the active player normal summons "Dragon" to zone 0 allowing for fastActions
    Then a fast-action window is open
    And the active player is player 2
    When the active player activates "Just Desserts" from set zone allowing for fastActions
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
    And the active player is player 2
    When the active player activates "Just Desserts" from set zone allowing for fastActions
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
    And the active player is player 2
    When the active player activates "Just Desserts" from set zone allowing for fastActions
    Then no pending resolution is open
    And available actions include EnterEndPhase
    And the active player is player 2
    And the chain is empty
