Feature: Catalog

Scenario: Catalog contains exactly 19 cards
    Then the catalog contains 19 cards

Scenario: Skull Servant has official stats
    Then catalog card "SkullServant" has level 1 attack 300 defense 200

Scenario: Instantiated Skull Servant can be normal summoned
    Given an instantiated Skull Servant is in player 1 hand in Main Phase 1 with empty zone 0
    Then instantiated Skull Servant can be normal summoned to zone 0
