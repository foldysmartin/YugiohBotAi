Feature: Available Actions

Scenario: Game over offers no actions
    Given the game ended with player 2 winning
    Then no actions are available

Scenario: Main Phase 1 offers EnterEndPhase
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    Then available actions include EnterEndPhase

Scenario: Main Phase 1 offers summon and set starters when legal
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And zone 0 is empty
    Then available actions include normal summon of "Dragon"
    And available actions include set monster "Dragon"
    And available actions include normal summon of "Dragon" to zone 0
    And available actions include set monster "Dragon" to zone 0

Scenario: Turn 2 plus Main Phase 1 offers EnterBattlePhase
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    Then available actions include EnterBattlePhase

Scenario: No summon or set actions after normal summon used
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And the active player has monster "Warrior" in hand
    And zone 0 is empty
    And zone 1 is empty
    And the active player normal summons "Dragon"
    And the active player selects zone 0
    Then no normal summon or set actions are available

Scenario: Main Phase 1 enumerates eligible summon and set starters
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has only monsters "Dragon" and "Warrior" in hand
    And zone 0 is empty
    And zone 2 is empty
    And zone 1 already has a face-up attack monster "Blocker"
    And zone 3 already has a face-up attack monster "Guardian"
    And zone 4 already has a face-up attack monster "Defender"
    Then available normal summon actions count is 2
    And available set monster actions count is 2

Scenario: Every available action succeeds when applied
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player has monster "Dragon" in hand
    And the active player has monster "Warrior" in hand
    And zone 0 is empty
    And zone 2 is empty
    And zone 1 already has a face-down defense monster "Sentinel"
    And zone 3 already has a face-up attack monster "Knight"
    And zone 4 already has a face-up attack monster "Wall"
    Then every available action succeeds when applied

Scenario: Monster summoned this turn is not offered for flip
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Warrior" in hand
    And zone 0 is empty
    And the active player sets "Warrior"
    And the active player selects zone 0
    Then flip monster in zone 0 is not available

Scenario: Battle Phase lists per-monster attacks when opponent has monsters
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack monster "Dragon" with 2500 atk and 2000 def
    And opponent zone 1 already has a face-up attack monster "Warrior" with 1800 atk and 1500 def
    And the active player enters Battle Phase
    Then direct attack is not available
    And available actions include Attack targeting opponent "Warrior"

Scenario: Tribute unavailable outside pending resolution
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Tribute"
    And the active player attempts to tribute "Tribute"
    Then the action fails with ActionNotAvailable Tribute

Scenario: PlaceDeckCard unavailable outside pending resolution
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "DeckCard" in hand
    And the active player attempts to place deck card "DeckCard"
    Then the action fails with ActionNotAvailable PlaceDeckCard

Scenario: A face-up spell on the field is not offered for activation
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 spell trap zone 0 has face-up spell "BlueMedicine"
    Then Activate is not available for "BlueMedicine"

Scenario: A set field spell whose activation condition is unmet is not offered for activation
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And player 1 field zone has face-down field spell "Unactivatable Field" that can never be activated
    Then Activate is not available for "Unactivatable Field"

Scenario: An equip spell is not offered for activation when no face-up monster is on the field
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-down defense monster "Hidden" with 500 atk and 500 def
    And the active player has spell "Equip With No Effect" in hand
    Then Activate is not available for "Equip With No Effect"
