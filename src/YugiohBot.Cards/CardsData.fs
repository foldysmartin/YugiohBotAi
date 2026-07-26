namespace YugiohBot.Cards

open YugiohBot.Board

open YugiohBot.Duel
module internal CardsData =

    let private monster key name attack defense level monsterType attribute =
        CardDefinition.Monster
            {| Key = key
               Name = name
               Attack = attack
               Defense = defense
               Level = level
               MonsterType = monsterType
               Attribute = attribute |}

    let private spell key name spellType =
        CardDefinition.Spell {| Key = key; Name = name; SpellType = spellType |}

    let private trap key name trapType =
        CardDefinition.Trap {| Key = key; Name = name; TrapType = trapType |}

    let all =
        [ monster "BasicInsect" "Basic Insect" 500 700 2 Insect Earth
          monster "BeaverWarrior" "Beaver Warrior" 1200 1500 4 BeastWarrior Earth
          monster "BigEye" "Big Eye" 1200 1000 4 Fiend Dark
          monster "BigInsect" "Big Insect" 1200 1500 4 Insect Earth
          monster "DragonZombie" "Dragon Zombie" 1600 0 3 Zombie Dark
          monster "Gokibore" "Gokibore" 1200 1400 4 Insect Earth
          monster "GreatWhite" "Great White" 1600 800 4 Fish Water
          monster "HerculesBeetle" "Hercules Beetle" 1500 2000 5 Insect Earth
          monster "HitotsuMeGiant" "Hitotsu-Me Giant" 1200 1000 4 Beast Earth
          monster "JudgeMan" "Judge Man" 2200 1500 6 Warrior Earth
          monster "KillerNeedle" "Killer Needle" 1200 1000 4 Insect Wind
          monster "Bladefly" "Bladefly" 600 350 2 Insect Wind
          monster "CrassClown" "Crass Clown" 1350 1400 4 Fiend Dark
          monster "DreamClown" "Dream Clown" 1200 900 3 Warrior Earth
          monster "ManEaterBug" "Man-Eater Bug" 450 600 2 Insect Earth
          monster "ReaperOfTheCards" "Reaper of the Cards" 1380 1930 5 Fiend Dark
          monster "Skelengel" "Skelengel" 900 400 2 Fairy Light
          monster "TheWickedWormBeast" "The Wicked Worm Beast" 1400 700 3 Beast Earth
          monster "MammothGraveyard" "Mammoth Graveyard" 1200 800 3 Zombie Earth
          monster "Megazowler" "Megazowler" 1800 2000 6 Dinosaur Earth
          monster "MysticalElf" "Mystical Elf" 800 2000 4 Spellcaster Light
          monster "OscilloHero2" "Oscillo Hero #2" 1000 500 3 Warrior Earth
          monster "PendulumMachine" "Pendulum Machine" 1750 2000 6 Machine Dark
          monster "PetitMoth" "Petit Moth" 300 200 1 Insect Earth
          monster "CocoonOfEvolution" "Cocoon of Evolution" 0 2000 3 Insect Earth
          monster "LarvaeMoth" "Larvae Moth" 500 400 2 Insect Earth
          monster "GreatMoth" "Great Moth" 2600 2500 8 Insect Earth
          monster "PerfectlyUltimateGreatMoth" "Perfectly Ultimate Great Moth" 3500 3000 8 Insect Earth
          monster "RockOgreGrotto1" "Rock Ogre Grotto #1" 800 1200 3 Rock Earth
          monster "SkullServant" "Skull Servant" 300 200 1 Zombie Dark
          monster "Swordstalker" "Swordstalker" 2000 1600 6 Warrior Dark
          monster "SevenColoredFish" "7 Colored Fish" 1800 800 4 Aqua Water
          monster "DarkElf" "Dark Elf" 2000 1500 5 Fairy Light
          spell "BlueMedicine" "Blue Medicine" SpellType.Normal
          spell "MooyanCurry" "Mooyan Curry" SpellType.Normal
          spell "ShieldAndSword" "Shield & Sword" SpellType.Normal
          spell "MachineConversionFactory" "Machine Conversion Factory" SpellType.Equip
          spell "Forest" "Forest" SpellType.Field
          spell "Wasteland" "Wasteland" SpellType.Field
          spell "PowerOfKaishin" "Power of Kaishin" SpellType.Equip
          spell "RaiseBodyHeat" "Raise Body Heat" SpellType.Equip
          spell "SilverBowAndArrow" "Silver Bow and Arrow" SpellType.Equip
          spell "SwordOfDarkDestruction" "Sword of Dark Destruction" SpellType.Equip
          trap "JustDesserts" "Just Desserts" TrapType.Normal ]
