Feature: Cards



Scenario: Card pool contains exactly 22 definitions

    Then the card pool contains 22 definitions



Scenario: Skull Servant has official stats

    Then card definition "SkullServant" has level 1 attack 300 defense 200



Scenario: Skull Servant has Zombie monster type

    Then card definition "SkullServant" has monster type Zombie



Scenario: Blue Medicine is a normal spell in the pool

    Then card definition "BlueMedicine" is a normal spell named "Blue Medicine"



Scenario: Forest is a field spell in the pool

    Then card definition "Forest" is a field spell named "Forest"



Scenario: build rejects wrong size

    Given a deck entry list with 39 Skull Servant cards

    When Cards.build is called on the deck entry list

    Then build fails with wrong size 39 expected 40



Scenario: build rejects too many copies

    Given a deck entry list with 4 Skull Servant cards and 36 other card definitions

    When Cards.build is called on the deck entry list

    Then build fails with too many copies of SkullServant



Scenario: Random deck has exactly 40 cards

    Given a random deck built from the card pool with seed 12345

    Then the random deck has 40 cards



Scenario: No definition key appears more than 3 times in a random deck

    Given a random deck built from the card pool with seed 12345

    Then no definition key appears more than 3 times in the random deck



Scenario: All cards in random deck come from the card pool

    Given a random deck built from the card pool with seed 12345

    Then all cards in the random deck come from the card pool



Scenario: Built Skull Servant can be normal summoned

    Given a built Skull Servant is in player 1 hand in Main Phase 1 with empty zone 0

    Then built Skull Servant can be normal summoned to zone 0



Scenario: Instantiated Blue Medicine is a normal spell

    When Blue Medicine is instantiated from the catalog

    Then the instantiated card is a normal spell named "Blue Medicine"



Scenario: Instantiated Forest is a field spell

    When Forest is instantiated from the catalog

    Then the instantiated card is a field spell named "Forest"



Scenario: buildRandom with empty pool fails

    When Cards.buildRandom is called with an empty card pool

    Then buildRandom fails with EmptyCardPool

