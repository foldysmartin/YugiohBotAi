Feature: Buff and flip composition

Scenario: Battle flip applies buff before damage then look-reorder
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And it is player 1's turn in Battle Phase on turn 2
    And zone 0 already has a face-up attack wind insect monster "WindAlly" with 1000 atk and 800 def
    And opponent zone 0 already has a face-down defense buff-flip monster "Wind Scout" with 600 atk and 350 def
    And zone 1 already has a face-up attack monster "Poke" with 200 atk and 100 def
    When player 1 attacks with "Poke" targeting opponent "Wind Scout"
    Then player 2 zone 0 has a face-up defense monster "Wind Scout"
    And zone 0 has effective attack 1500 and defense 800
    And opponent zone 0 has effective attack 1100 and defense 350
    And battle flip effect opened after damage calculation
    And resolving card is "Wind Scout"
    And only reorder deck actions are available for player 2
    When player 2 reorders deck top to "C", "A", "B", "D", "E"
    Then player 2 deck top from top should be "C", "A", "B", "D", "E", "F"
    And resolving card is none
    And zone 0 has effective attack 1500 and defense 800
    And opponent zone 0 has effective attack 1100 and defense 350
