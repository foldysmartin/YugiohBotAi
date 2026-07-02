Feature: DeckBuilder

Scenario: validateEntries rejects wrong size
    Given a deck entry list with 39 Skull Servant cards
    When validateEntries is called on the deck entry list
    Then validation fails with wrong size 39 expected 40

Scenario: validateEntries rejects too many copies
    Given a deck entry list with 4 Skull Servant cards and 36 other catalog cards
    When validateEntries is called on the deck entry list
    Then validation fails with too many copies of SkullServant

Scenario: Random deck has exactly 40 cards
    Given a random deck built from the catalog with seed 12345
    Then the random deck has 40 cards

Scenario: No catalog key appears more than 3 times in a random deck
    Given a random deck built from the catalog with seed 12345
    Then no catalog key appears more than 3 times in the random deck

Scenario: All cards in random deck come from the catalog pool
    Given a random deck built from the catalog with seed 12345
    Then all cards in the random deck come from the catalog pool

Scenario: Shuffled deck order differs from unshuffled
    Given an unshuffled deck of 40 distinct catalog cards with seed 12345
    When the deck is shuffled with seed 12345
    Then the shuffled deck order differs from the unshuffled
