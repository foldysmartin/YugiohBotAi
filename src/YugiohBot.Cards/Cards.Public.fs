namespace YugiohBot.Cards

open YugiohBot.CardEffects
open YugiohBot.Duel
open YugiohBot.Shuffle

type CardDefinition =
    | Monster of
        {| Key: string
           Name: string
           Attack: int
           Defense: int
           Level: int
           MonsterType: MonsterType |}
    | Spell of {| Key: string; Name: string; SpellType: SpellType |}

type DeckError =
    | WrongSize of expected: int * actual: int
    | TooManyCopies of definitionKey: string * count: int
    | EmptyCardPool

module CardDefinition =
    let key = function
        | Monster monster -> monster.Key
        | Spell spell -> spell.Key

    let name = function
        | Monster monster -> monster.Name
        | Spell spell -> spell.Name

module internal CardsData =

    let private monster key name attack defense level monsterType =
        Monster
            {| Key = key
               Name = name
               Attack = attack
               Defense = defense
               Level = level
               MonsterType = monsterType |}

    let private spell key name spellType =
        Spell {| Key = key; Name = name; SpellType = spellType |}

    let all =
        [ monster "BasicInsect" "Basic Insect" 500 700 2 Insect
          monster "BeaverWarrior" "Beaver Warrior" 1200 1500 4 BeastWarrior
          monster "BigEye" "Big Eye" 1200 1000 4 Fiend
          monster "BigInsect" "Big Insect" 1200 1500 4 Insect
          monster "DragonZombie" "Dragon Zombie" 1600 0 3 Zombie
          monster "Gokibore" "Gokibore" 1200 1400 4 Insect
          monster "GreatWhite" "Great White" 1600 800 4 Fish
          monster "HerculesBeetle" "Hercules Beetle" 1500 2000 5 Insect
          monster "HitotsuMeGiant" "Hitotsu-Me Giant" 1200 1000 4 Beast
          monster "JudgeMan" "Judge Man" 2200 1500 6 Warrior
          monster "KillerNeedle" "Killer Needle" 1200 1000 4 Insect
          monster "MammothGraveyard" "Mammoth Graveyard" 1200 800 3 Zombie
          monster "Megazowler" "Megazowler" 1800 2000 6 Dinosaur
          monster "MysticalElf" "Mystical Elf" 800 2000 4 Spellcaster
          monster "OscilloHero2" "Oscillo Hero #2" 1000 500 3 Warrior
          monster "PendulumMachine" "Pendulum Machine" 1750 2000 6 Machine
          monster "PetitMoth" "Petit Moth" 300 200 1 Insect
          monster "RockOgreGrotto1" "Rock Ogre Grotto #1" 800 1200 3 Rock
          monster "SkullServant" "Skull Servant" 300 200 1 Zombie
          monster "Swordstalker" "Swordstalker" 2000 1600 6 Warrior
          spell "BlueMedicine" "Blue Medicine" Normal
          spell "MooyanCurry" "Mooyan Curry" Normal
          spell "MachineConversionFactory" "Machine Conversion Factory" Equip
          spell "Forest" "Forest" Field ]

module internal CardsLogic =

    let private deckSize = 40
    let private maxCopies = 3

    let instantiate (definition: CardDefinition) : Card =
        match definition with
        | Monster monster ->
            let baseCard =
                CardEffects.monsterCard
                    monster.Name
                    monster.Attack
                    monster.Defense
                    monster.Level
                    monster.MonsterType

            match monster.Key with
            | "BigEye" -> { baseCard with resolveFlip = CardEffects.lookReorderResolveFlip 5 }
            | _ -> baseCard
        | Spell spell ->
            match spell.Key with
            | "BlueMedicine" -> CardEffects.blueMedicineCard ()
            | "MooyanCurry" -> CardEffects.mooyanCurryCard ()
            | "MachineConversionFactory" -> CardEffects.machineConversionFactoryCard ()
            | "Forest" -> CardEffects.forestCard ()
            | _ -> failwith $"Unknown spell definition key: {spell.Key}"

    let validateEntries (entries: CardDefinition list) : Result<unit, DeckError> =
        let actual = entries.Length

        if actual <> deckSize then
            Error (WrongSize (deckSize, actual))
        else
            match
                entries
                |> List.countBy CardDefinition.key
                |> List.tryFind (fun (_, count) -> count > maxCopies)
            with
            | Some (key, count) -> Error (TooManyCopies (key, count))
            | None -> Ok ()

    let build (definitions: CardDefinition list) : Result<Card list, DeckError> =
        validateEntries definitions
        |> Result.map (fun () -> List.map instantiate definitions)

    let buildRandom (rng: System.Random) (pool: CardDefinition list) : Result<Card list, DeckError> =
        if List.isEmpty pool then
            Error EmptyCardPool
        else
            let expanded =
                pool
                |> List.collect (fun definition -> List.init maxCopies (fun _ -> definition))

            let selected =
                Shuffle.shuffle rng expanded
                |> List.take deckSize

            selected
            |> List.map instantiate
            |> Ok

module Cards =
    let all = CardsData.all
    let instantiate = CardsLogic.instantiate
    let build = CardsLogic.build
    let buildRandom = CardsLogic.buildRandom
