namespace YugiohBot.Catalog

open YugiohBot.CardEffects

type CatalogCard =
    { Key: string
      Name: string
      Attack: int
      Defense: int
      Level: int }

module internal CatalogData =

    let private card key name attack defense level =
        { Key = key; Name = name; Attack = attack; Defense = defense; Level = level }

    let all =
        [ card "BasicInsect" "Basic Insect" 500 700 2
          card "BeaverWarrior" "Beaver Warrior" 1200 1500 4
          card "BigInsect" "Big Insect" 1200 1500 4
          card "DragonZombie" "Dragon Zombie" 1600 0 3
          card "Gokibore" "Gokibore" 1200 1400 4
          card "GreatWhite" "Great White" 1600 800 4
          card "HerculesBeetle" "Hercules Beetle" 1500 2000 5
          card "HitotsuMeGiant" "Hitotsu-Me Giant" 1200 1000 4
          card "JudgeMan" "Judge Man" 2200 1500 6
          card "KillerNeedle" "Killer Needle" 1200 1000 4
          card "MammothGraveyard" "Mammoth Graveyard" 1200 800 3
          card "Megazowler" "Megazowler" 1800 2000 6
          card "MysticalElf" "Mystical Elf" 800 2000 4
          card "OscilloHero2" "Oscillo Hero #2" 1000 500 3
          card "PendulumMachine" "Pendulum Machine" 1750 2000 6
          card "PetitMoth" "Petit Moth" 300 200 1
          card "RockOgreGrotto1" "Rock Ogre Grotto #1" 800 1200 3
          card "SkullServant" "Skull Servant" 300 200 1
          card "Swordstalker" "Swordstalker" 2000 1600 6 ]

module Catalog =
    let all = CatalogData.all

    let instantiate (catalogCard: CatalogCard) =
        CardEffects.monsterCard
            catalogCard.Name
            catalogCard.Attack
            catalogCard.Defense
            catalogCard.Level
