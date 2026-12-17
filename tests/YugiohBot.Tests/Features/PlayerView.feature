Feature: Player view

# PlayerView.project redacts a duel into what one player may observe (spec §7.1).

Scenario: The viewer sees their own hand cards
    Given player 1 deck top to bottom is "A", "B", "C"
    And player 1 has spell "BlueMedicine" in hand
    And the active player has monster "Knight" in hand
    When player 1 views the duel
    Then the viewer's hand is "Knight", "BlueMedicine"

Scenario: The opponent's hand appears as a count with no visible cards
    Given player 1 deck top to bottom is "A", "B", "C"
    And player 2 has spell "BlueMedicine" in hand
    And player 2 has spell "Forest" in hand
    When player 1 views the duel
    Then the opponent's hand shows 2 cards with none visible

Scenario: An opponent's set monster appears face-down with no card data
    Given player 1 deck top to bottom is "A", "B", "C"
    And opponent zone 0 already has a face-down defense monster "Hidden" with 1000 atk and 1000 def
    When player 1 views the duel
    Then the opponent's monster zone 0 is face-down
    And the view holds no card data for "Hidden"

Scenario: The viewer sees their own set cards
    Given player 1 deck top to bottom is "A", "B", "C"
    And zone 0 already has a face-down defense monster "Hidden"
    And player 1 spell trap zone 1 has face-down spell "Secret"
    When player 1 views the duel
    Then the viewer's monster zone 0 is set with "Hidden"
    And the viewer's spell trap zone 1 is set with "Secret"
    When player 2 views the duel
    Then the opponent's monster zone 0 is face-down
    And the opponent's spell trap zone 1 is face-down
    And the view holds no card data for "Hidden"
    And the view holds no card data for "Secret"

Scenario: An opponent's face-down field spell appears face-down
    Given player 1 deck top to bottom is "A", "B", "C"
    And player 2 field zone has face-down field spell "Forest"
    When player 1 views the duel
    Then the opponent's field zone is face-down
    And the view holds no card data for "Forest"

Scenario: Face-up spells and traps show their card to both players
    Given player 1 deck top to bottom is "A", "B", "C"
    And player 1 spell trap zone 2 has face-up spell "Open Book"
    And player 1 field zone has face-up field spell "Forest"
    When player 1 views the duel
    Then the viewer's spell trap zone 2 is face-up with "Open Book"
    And the viewer's field zone is face-up with "Forest"
    When player 2 views the duel
    Then the opponent's spell trap zone 2 is face-up with "Open Book"
    And the opponent's field zone is face-up with "Forest"

Scenario: Publicly revealed cards show their card data to the opponent
    Given player 1 deck top to bottom is "A", "B", "C"
    And opponent zone 3 already has a face-down defense monster "Hidden" with 1000 atk and 1000 def
    And player 2 spell trap zone 4 has face-down spell "Secret"
    And player 2 has spell "BlueMedicine" in hand
    And player 2 has spell "Forest" in hand
    And card "Hidden" is publicly revealed
    And card "Secret" is publicly revealed
    And card "BlueMedicine" is publicly revealed
    When player 1 views the duel
    Then the opponent's monster zone 3 is revealed as "Hidden"
    And the opponent's spell trap zone 4 is revealed as "Secret"
    And the opponent's hand shows 2 cards with "BlueMedicine" visible

Scenario: The viewer's deck contents are listed and exclude cards pulled out by a look
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F", "G"
    And player 2 zone 0 already has a face-down defense look-reorder monster "Big Eye"
    When player 2 flips monster in zone 0
    And player 2 views the duel
    Then the viewer's deck contents are "F", "G"

Scenario: Cards the viewer is looking at appear in LookingAt
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And player 2 zone 0 already has a face-down defense look-reorder monster "Big Eye"
    When player 2 flips monster in zone 0
    And player 2 views the duel
    Then the viewer is looking at "A", "B", "C", "D", "E"

Scenario: The opponent's deck count includes cards pulled out by their look
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And player 2 zone 0 already has a face-down defense look-reorder monster "Big Eye"
    When player 2 flips monster in zone 0
    And player 1 views the duel
    Then the opponent's deck count is 6
    And the view holds no card data for "A"
    And the view holds no card data for "F"

Scenario: A face-up monster shows its position, effective stats and modifications
    Given player 1 deck top to bottom is "A", "B", "C"
    And zone 1 already has a face-up Dark monster "Knight" with 1000 atk and 1200 def and attack modifier 300 and defense modifier -200
    When player 1 views the duel
    Then the viewer's monster zone 1 shows "Knight" face-up attack with 1300 attack, 1000 defense and 2 modifications
    When player 2 views the duel
    Then the opponent's monster zone 1 shows "Knight" face-up attack with 1300 attack, 1000 defense and 2 modifications

Scenario: A finished duel shows the winner to both viewers
    Given the game ended with player 1 winning
    When player 1 views the duel
    Then the view shows player 1 as the winner
    When player 2 views the duel
    Then the view shows player 1 as the winner

Scenario: Normal summon availability is visible for both players
    Given player 1 deck top to bottom is "A", "B", "C"
    And the active player has monster "Knight" in hand
    When the active player normal summons "Knight"
    And the active player selects zone 0
    And player 2 views the duel
    Then the view shows normal summon unavailable for player 1
    And the view shows normal summon available for player 2

# Observed events (spec §7.2): phase entries are dropped, and hidden card ids are removed.

Scenario: An opponent's look event carries a count and no card ids
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And player 2 zone 0 already has a face-down defense look-reorder monster "Big Eye"
    When player 2 flips monster in zone 0
    And player 2 reorders deck top to "C", "A", "B", "D", "E"
    And player 1 views the duel
    Then the observed events include a deck look by player 2 of 5 cards from "Big Eye"
    And the observed events include 5 cards placed on top of player 2's deck
    And no observed event mentions "A", "B", "C", "D", "E"

Scenario: A set card's event carries no card id
    Given player 1 deck top to bottom is "A", "B", "C"
    And the active player has monster "Mystery" in hand
    When the active player sets "Mystery"
    And the active player selects zone 0
    And player 2 views the duel
    Then the observed events include a set by player 1 in monster zone 0
    And no observed event mentions "Mystery"

Scenario: A flip makes the card's id appear in later events
    Given player 1 has a deck of 10 cards
    And player 2 has a deck of 10 cards
    When a game is created with player 1 going first
    And the active player has monster "Mystery" in hand
    And the active player sets "Mystery"
    And the active player selects zone 0
    And the active player ends their turn
    And the active player ends their turn
    And the active player flips monster in zone 0
    And player 2 views the duel
    Then the observed events include a set by player 1 in monster zone 0
    And the first observed event mentioning "Mystery" is its flip summon

Scenario: A card placed back on the deck and looked at again is still credited to its owner's deck
    Given player 2 deck top to bottom is "A", "B", "C", "D", "E", "F"
    And player 2 zone 0 already has a face-down defense look-reorder monster "Big Eye"
    And player 2 zone 1 already has a face-down defense look-reorder monster "Big Eye"
    When player 2 flips monster in zone 0
    And player 2 reorders deck top to "C", "A", "B", "D", "E"
    And player 2 flips monster in zone 1
    And player 1 views the duel
    Then the observed events include 5 cards placed on top of player 2's deck
    And the opponent's deck count is 6

Scenario: A special summon is observed with its card id
    Given player 1 has a deck of 40 cards
    And player 2 has a deck of 40 cards
    When a game is created with player 1 going first
    And zone 0 already has a face-up attack monster "Petit Moth" with 300 atk and 200 def
    And player 1 spell trap zone 0 has face-up "Cocoon of Evolution" equipped to "Petit Moth" activated on turn 1
    And the active player has catalog monster "Larvae Moth" in hand
    And turns advance until turn 5
    And the active player special summons "Larvae Moth"
    And the active player tributes "Petit Moth"
    And the active player selects summon position Face-Up Attack
    And the active player selects zone 1
    And player 2 views the duel
    Then the observed events include a special summon of "Larvae Moth" by player 1 in monster zone 1
