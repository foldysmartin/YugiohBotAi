Feature: Cards



Scenario: Card pool contains exactly 44 definitions

    Then the card pool contains 44 definitions



Scenario: Skull Servant has official stats

    Then card definition "SkullServant" has level 1 attack 300 defense 200



Scenario: Skull Servant has Zombie monster type

    Then card definition "SkullServant" has monster type Zombie



Scenario: Skull Servant has Dark attribute

    Then card definition "SkullServant" has attribute Dark



Scenario: Mystical Elf has Light attribute

    Then card definition "MysticalElf" has attribute Light



Scenario: Killer Needle has Wind attribute

    Then card definition "KillerNeedle" has attribute Wind



Scenario: Bladefly has official stats

    Then card definition "Bladefly" has level 2 attack 600 defense 350



Scenario: Bladefly has Insect monster type

    Then card definition "Bladefly" has monster type Insect



Scenario: Bladefly has Wind attribute

    Then card definition "Bladefly" has attribute Wind



Scenario: Cocoon of Evolution has official stats

    Then card definition "CocoonOfEvolution" has level 3 attack 0 defense 2000



Scenario: Cocoon of Evolution has Insect monster type

    Then card definition "CocoonOfEvolution" has monster type Insect



Scenario: Cocoon of Evolution has Earth attribute

    Then card definition "CocoonOfEvolution" has attribute Earth



Scenario: Larvae Moth has official stats

    Then card definition "LarvaeMoth" has level 2 attack 500 defense 400



Scenario: Larvae Moth has Insect monster type

    Then card definition "LarvaeMoth" has monster type Insect



Scenario: Larvae Moth has Earth attribute

    Then card definition "LarvaeMoth" has attribute Earth



Scenario: Great Moth has official stats

    Then card definition "GreatMoth" has level 8 attack 2600 defense 2500



Scenario: Great Moth has Insect monster type

    Then card definition "GreatMoth" has monster type Insect



Scenario: Great Moth has Earth attribute

    Then card definition "GreatMoth" has attribute Earth



Scenario: Perfectly Ultimate Great Moth has official stats

    Then card definition "PerfectlyUltimateGreatMoth" has level 8 attack 3500 defense 3000



Scenario: Perfectly Ultimate Great Moth has Insect monster type

    Then card definition "PerfectlyUltimateGreatMoth" has monster type Insect



Scenario: Perfectly Ultimate Great Moth has Earth attribute

    Then card definition "PerfectlyUltimateGreatMoth" has attribute Earth



Scenario: Man-Eater Bug has official stats

    Then card definition "ManEaterBug" has level 2 attack 450 defense 600



Scenario: Reaper of the Cards has official stats

    Then card definition "ReaperOfTheCards" has level 5 attack 1380 defense 1930



Scenario: Skelengel has official stats

    Then card definition "Skelengel" has level 2 attack 900 defense 400



Scenario: The Wicked Worm Beast has official stats

    Then card definition "TheWickedWormBeast" has level 3 attack 1400 defense 700



Scenario: Blue Medicine is a normal spell in the pool

    Then card definition "BlueMedicine" is a normal spell named "Blue Medicine"



Scenario: Mooyan Curry is a normal spell in the pool

    Then card definition "MooyanCurry" is a normal spell named "Mooyan Curry"



Scenario: Shield & Sword is a normal spell in the pool

    Then card definition "ShieldAndSword" is a normal spell named "Shield & Sword"



Scenario: Machine Conversion Factory is an equip spell in the pool

    Then card definition "MachineConversionFactory" is an equip spell named "Machine Conversion Factory"



Scenario: Forest is a field spell in the pool

    Then card definition "Forest" is a field spell named "Forest"



Scenario: Wasteland is a field spell in the pool

    Then card definition "Wasteland" is a field spell named "Wasteland"



Scenario: Seven Colored Fish has official stats

    Then card definition "SevenColoredFish" has level 4 attack 1800 defense 800



Scenario: Seven Colored Fish has Aqua monster type

    Then card definition "SevenColoredFish" has monster type Aqua



Scenario: Seven Colored Fish has Water attribute

    Then card definition "SevenColoredFish" has attribute Water



Scenario: Dark Elf has official stats

    Then card definition "DarkElf" has level 5 attack 2000 defense 1500



Scenario: Dark Elf has Fairy monster type

    Then card definition "DarkElf" has monster type Fairy



Scenario: Dark Elf has Light attribute

    Then card definition "DarkElf" has attribute Light



Scenario: Power of Kaishin is an equip spell in the pool

    Then card definition "PowerOfKaishin" is an equip spell named "Power of Kaishin"



Scenario: Raise Body Heat is an equip spell in the pool

    Then card definition "RaiseBodyHeat" is an equip spell named "Raise Body Heat"



Scenario: Silver Bow and Arrow is an equip spell in the pool

    Then card definition "SilverBowAndArrow" is an equip spell named "Silver Bow and Arrow"



Scenario: Sword of Dark Destruction is an equip spell in the pool

    Then card definition "SwordOfDarkDestruction" is an equip spell named "Sword of Dark Destruction"



Scenario: Just Desserts is a normal trap in the pool

    Then card definition "JustDesserts" is a normal trap named "Just Desserts"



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



Scenario: Instantiated Mooyan Curry is a normal spell

    When Mooyan Curry is instantiated from the catalog

    Then the instantiated card is a normal spell named "Mooyan Curry"



Scenario: Instantiated Shield & Sword is a normal spell

    When Shield & Sword is instantiated from the catalog

    Then the instantiated card is a normal spell named "Shield & Sword"



Scenario: Instantiated Machine Conversion Factory is an equip spell

    When Machine Conversion Factory is instantiated from the catalog

    Then the instantiated card is an equip spell named "Machine Conversion Factory"



Scenario: Instantiated Forest is a field spell

    When Forest is instantiated from the catalog

    Then the instantiated card is a field spell named "Forest"



Scenario: Instantiated Wasteland is a field spell

    When Wasteland is instantiated from the catalog

    Then the instantiated card is a field spell named "Wasteland"



Scenario: Instantiated Seven Colored Fish is an Aqua monster

    When Seven Colored Fish is instantiated from the catalog

    Then the instantiated card is a monster named "7 Colored Fish" with type Aqua and attribute Water



Scenario: Instantiated Dark Elf is a Fairy monster

    When Dark Elf is instantiated from the catalog

    Then the instantiated card is a monster named "Dark Elf" with type Fairy and attribute Light



Scenario: Instantiated Bladefly is an Insect monster

    When Bladefly is instantiated from the catalog

    Then the instantiated card is a monster named "Bladefly" with type Insect and attribute Wind



Scenario: Instantiated Cocoon of Evolution is an Insect monster

    When Cocoon of Evolution is instantiated from the catalog

    Then the instantiated card is a monster named "Cocoon of Evolution" with type Insect and attribute Earth



Scenario: Instantiated Larvae Moth is an Insect monster

    When Larvae Moth is instantiated from the catalog

    Then the instantiated card is a monster named "Larvae Moth" with type Insect and attribute Earth



Scenario: Instantiated Great Moth is an Insect monster

    When Great Moth is instantiated from the catalog

    Then the instantiated card is a monster named "Great Moth" with type Insect and attribute Earth



Scenario: Instantiated Perfectly Ultimate Great Moth is an Insect monster

    When Perfectly Ultimate Great Moth is instantiated from the catalog

    Then the instantiated card is a monster named "Perfectly Ultimate Great Moth" with type Insect and attribute Earth



Scenario: Instantiated Power of Kaishin is an equip spell

    When Power of Kaishin is instantiated from the catalog

    Then the instantiated card is an equip spell named "Power of Kaishin"



Scenario: Instantiated Raise Body Heat is an equip spell

    When Raise Body Heat is instantiated from the catalog

    Then the instantiated card is an equip spell named "Raise Body Heat"



Scenario: Instantiated Silver Bow and Arrow is an equip spell

    When Silver Bow and Arrow is instantiated from the catalog

    Then the instantiated card is an equip spell named "Silver Bow and Arrow"



Scenario: Instantiated Sword of Dark Destruction is an equip spell

    When Sword of Dark Destruction is instantiated from the catalog

    Then the instantiated card is an equip spell named "Sword of Dark Destruction"



Scenario: buildRandom with empty pool fails

    When Cards.buildRandom is called with an empty card pool

    Then buildRandom fails with EmptyCardPool

