Feature: Dream Clown destroy opponent monster

Scenario: FUA to FUD via ChangePosition destroys opponent monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack dream clown monster "Dream Clown"
    And opponent zone 1 already has a face-up attack monster "Target" with 1800 atk and 1500 def
    When the active player changes position of monster in zone 0
    Then resolving card is "Dream Clown"
    And only clown target actions are available for player 1
    When the active player selects opponent target "Target"
    Then opponent zone 1 is empty
    And player 2 graveyard top is "Target"
    And resolving card is none

Scenario: Target face-up Attack opponent monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack dream clown monster "Dream Clown"
    And opponent zone 0 already has a face-up attack monster "Attacker" with 2000 atk and 1000 def
    When the active player changes position of monster in zone 0
    And the active player selects opponent target "Attacker"
    Then opponent zone 0 is empty
    And player 2 graveyard top is "Attacker"

Scenario: Target face-up Defense opponent monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack dream clown monster "Dream Clown"
    And opponent zone 1 already has a face-up defense monster "Wall" with 500 atk and 1500 def
    When the active player changes position of monster in zone 0
    And the active player selects opponent target "Wall"
    Then opponent zone 1 is empty
    And player 2 graveyard top is "Wall"

Scenario: Target face-down Defense opponent monster
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack dream clown monster "Dream Clown"
    And opponent zone 2 already has a face-down defense monster "Trap" with 500 atk and 1500 def
    When the active player changes position of monster in zone 0
    And the active player selects opponent target "Trap"
    Then opponent zone 2 is empty
    And player 2 graveyard top is "Trap"

Scenario: Empty opponent field resolves without pending
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack dream clown monster "Dream Clown"
    When the active player changes position of monster in zone 0
    Then no pending resolution is open
    And zone 0 has a face-up defense monster "Dream Clown"

Scenario: Invalid SelectTarget fails
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack dream clown monster "Dream Clown"
    And opponent zone 0 already has a face-up attack monster "Target" with 1800 atk and 1500 def
    And player 1 has deck card "Decoy" registered
    When the active player changes position of monster in zone 0
    When the active player attempts to select opponent target "Decoy"
    Then the action fails with InvalidSelectTarget

Scenario: FlipSummon does not trigger destroy effect
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-down defense dream clown monster "Dream Clown"
    And opponent zone 0 already has a face-up attack monster "Target" with 1800 atk and 1500 def
    When the active player flips monster in zone 0
    Then no pending resolution is open
    And zone 0 has a face-up attack monster "Dream Clown"
    And opponent zone 0 has a face-up attack monster "Target"

Scenario: Battle flip does not trigger destroy effect
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And it is player 1's turn in Battle Phase on turn 2
    And player 1 zone 0 already has a face-up attack monster "Scout" with 800 atk and 1000 def
    And opponent zone 0 already has a face-down defense dream clown monster "Dream Clown" with 1200 atk and 900 def
    When player 1 attacks with "Scout" targeting opponent "Dream Clown"
    Then opponent zone 0 has a face-up defense monster "Dream Clown"
    And no pending resolution is open
    And player 2 graveyard is empty

Scenario: Active player is clown controller during target selection
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player ends their turn
    And the active player ends their turn
    And zone 0 already has a face-up attack dream clown monster "Dream Clown"
    And opponent zone 0 already has a face-up attack monster "Target" with 1800 atk and 1500 def
    When the active player changes position of monster in zone 0
    Then the active player is player 1
    And only clown target actions are available for player 1
