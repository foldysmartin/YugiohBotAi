Feature: Main Phase 1
    After game creation the active player begins in Main Phase 1.

Scenario: Ending turn on turn 1 swaps to player 2 and auto-draws
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    Then the active player is player 2
    And turn number is 2
    And the phase is Main Phase 1
    And player 2 has 6 cards in hand
    And player 2 has 4 cards in deck
    And the game is not over

Scenario: Ending turn on turn 2 plus swaps player increments turn and auto-draws
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    Then the active player is player 1
    And turn number is 3
    And the phase is Main Phase 1
    And player 1 has 6 cards in hand
    And player 1 has 4 cards in deck

Scenario: Turn 1 does not offer Enter Battle Phase
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    Then EnterBattlePhase is not available

Scenario: Turn 2 plus Main Phase 1 offers EnterBattlePhase and EnterEndPhase
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    Then available actions include EnterBattlePhase
    And available actions include EnterEndPhase

Scenario: Entering Battle Phase on turn 2 plus sets phase
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player enters Battle Phase
    Then the phase is Battle Phase
    And turn number is 2

Scenario: Battle Phase offers EnterMainPhase2 and EnterEndPhase when no monsters
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player enters Battle Phase
    Then available actions include EnterMainPhase2
    And available actions include EnterEndPhase

Scenario: Can skip Battle Phase and end turn from Main Phase 1 on turn 2 plus
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    Then the active player is player 1
    And turn number is 3
    And the phase is Main Phase 1

Scenario: Ending turn from Battle Phase advances to next player Main Phase 1
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the game is in Battle Phase on turn 2
    And the active player ends their turn
    Then the active player is player 2
    And turn number is 3
    And the phase is Main Phase 1

Scenario: Game over offers no actions
    Given the game ended with player 2 winning
    Then no actions are available

Scenario: Cannot end turn when game is over
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the game becomes over with player 2 winning
    And the active player attempts to end their turn
    Then the action fails with GameIsOver

Scenario: Normal summon places monster face-up attack in empty zone
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And zone 0 is empty
    And the active player normal summons "Dragon" to zone 0
    Then zone 0 has a face-up attack monster "Dragon"
    And the active player has 5 cards in hand
    And the active player has used normal summon this turn

Scenario: Normal summon with no fast effects returns to idle Main Phase without Pass
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And the active player normal summons "Dragon" to zone 0 allowing for fastActions
    Then no pending resolution is open
    And available actions do not include Pass
    And available actions include EnterEndPhase
    And the active player is player 1
    And zone 0 has a face-up attack monster "Dragon"

Scenario: Set monster places monster face-down defense in empty zone
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Warrior" in hand
    And zone 2 is empty
    And the active player sets "Warrior" to zone 2
    Then zone 2 has a face-down defense monster "Warrior"
    And the active player has 5 cards in hand
    And the active player has used normal summon this turn

Scenario: Cannot set after normal summon in the same turn
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And the active player has monster "Warrior" in hand
    And zone 0 is empty
    And zone 1 is empty
    And the active player normal summons "Dragon"
    And the active player selects zone 0
    And the active player attempts to set "Warrior"
    Then the action fails with NormalSummonAlreadyUsed

Scenario: Cannot normal summon after set in the same turn
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And the active player has monster "Warrior" in hand
    And zone 0 is empty
    And zone 1 is empty
    And the active player sets "Dragon"
    And the active player selects zone 0
    And the active player attempts to normal summon "Warrior"
    Then the action fails with NormalSummonAlreadyUsed

Scenario: Phase transitions and other starters blocked during pending summon
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And the active player has monster "Warrior" in hand
    And zone 0 is empty
    And zone 1 is empty
    And the active player normal summons "Dragon"
    Then EnterEndPhase is not available
    And normal summon of "Warrior" is not available
    And available actions include select zone 0

Scenario: Cannot summon to occupied zone
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Guardian"
    And the active player has monster "Dragon" in hand
    And the active player normal summons "Dragon"
    Then select zone 0 is not available

Scenario: Cannot summon card not in hand
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 is empty
    And the active player attempts to normal summon with an unknown card to zone 0
    Then the action fails with CardNotInHand

Scenario: Cannot summon to invalid zone index
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And the active player normal summons "Dragon"
    And the active player attempts to select zone 5
    Then the action fails with ActionNotAvailable SelectZone

Scenario: Cannot summon in Battle Phase
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And the game is in Battle Phase on turn 2
    And the active player attempts to normal summon "Dragon" to zone 0
    Then the action fails with ActionNotAvailable NormalSummon

Scenario: Cannot summon when game is over
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And the game becomes over with player 2 winning
    And the active player attempts to normal summon "Dragon" to zone 0
    Then the action fails with GameIsOver

Scenario: Flip monster turns face-down defense to face-up attack
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 1 already has a face-down defense monster "Sentinel"
    And the active player flips monster in zone 1
    Then zone 1 has a face-up attack monster "Sentinel"

Scenario: Change position toggles face-up attack to face-up defense
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 2 already has a face-up attack monster "Knight"
    And the active player changes position of monster in zone 2
    Then zone 2 has a face-up defense monster "Knight"

Scenario: Change position toggles face-up defense to face-up attack
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 2 already has a face-up defense monster "Knight"
    And the active player changes position of monster in zone 2
    Then zone 2 has a face-up attack monster "Knight"

Scenario: Cannot flip monster summoned this turn
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Warrior" in hand
    And zone 0 is empty
    And the active player sets "Warrior" to zone 0
    And the active player attempts to flip monster in zone 0
    Then the action fails with MonsterSummonedThisTurn 0

Scenario: Cannot change position of monster summoned this turn
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And zone 0 is empty
    And the active player normal summons "Dragon" to zone 0
    And the active player attempts to change position of monster in zone 0
    Then the action fails with MonsterSummonedThisTurn 0

Scenario: Cannot flip monster twice in the same turn
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 1 already has a face-down defense monster "Sentinel"
    And the active player flips monster in zone 1
    And the active player attempts to change position of monster in zone 1
    Then the action fails with PositionAlreadyChanged 1

Scenario: Cannot flip face-up monster after flip summon
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 1 already has a face-down defense monster "Sentinel"
    And the active player flips monster in zone 1
    And the active player attempts to flip monster in zone 1
    Then the action fails with PositionAlreadyChanged 1

Scenario: Cannot flip when position already changed this turn
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 1 already has a face-down defense monster "Sentinel" with position changed this turn
    And the active player attempts to flip monster in zone 1
    Then the action fails with PositionAlreadyChanged 1

Scenario: Cannot change position twice in the same turn
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 2 already has a face-up attack monster "Knight"
    And the active player changes position of monster in zone 2
    And the active player attempts to change position of monster in zone 2
    Then the action fails with PositionAlreadyChanged 2

Scenario: Cannot flip face-up monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Guardian"
    And the active player attempts to flip monster in zone 0
    Then the action fails with InvalidPositionForFlip 0

Scenario: Cannot change position of face-down monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 1 already has a face-down defense monster "Sentinel"
    And the active player attempts to change position of monster in zone 1
    Then the action fails with InvalidPositionForChange 1

Scenario: Cannot flip empty zone
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 3 is empty
    And the active player attempts to flip monster in zone 3
    Then the action fails with ZoneEmpty 3

Scenario: Cannot flip invalid zone index
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player attempts to flip monster in invalid zone 5
    Then the action fails with InvalidZoneIndex 5

Scenario: Cannot flip in Battle Phase
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 1 already has a face-down defense monster "Sentinel"
    And the game is in Battle Phase on turn 2
    And the active player attempts to flip monster in zone 1
    Then the action fails with ActionNotAvailable FlipMonster

Scenario: Summon flip and change position in one Main Phase 1
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Dragon" in hand
    And zone 0 is empty
    And zone 1 already has a face-down defense monster "Sentinel"
    And zone 2 already has a face-up attack monster "Knight"
    And the active player normal summons "Dragon" to zone 0
    And the active player flips monster in zone 1
    And the active player changes position of monster in zone 2
    Then zone 0 has a face-up attack monster "Dragon"
    And zone 1 has a face-up attack monster "Sentinel"
    And zone 2 has a face-up defense monster "Knight"

Scenario: Available actions include flip and change when legal
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And zone 1 already has a face-down defense monster "Sentinel"
    And zone 2 already has a face-up attack monster "Knight"
    Then available actions include flip monster in zone 1
    And available actions include change position of monster in zone 2

Scenario: Cannot normal summon non-monster card
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has non-monster "Trap Hole" in hand
    And zone 0 is empty
    And the active player attempts to normal summon non-monster "Trap Hole" to zone 0
    Then the action fails with NotAMonster
