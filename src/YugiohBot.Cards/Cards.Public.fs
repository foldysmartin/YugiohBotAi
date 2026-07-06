namespace YugiohBot.Cards

open YugiohBot.CardEffects
open YugiohBot.Duel

type CardDefinition =
    { Key: string
      Name: string
      Attack: int
      Defense: int
      Level: int }

type DeckError =
    | WrongSize of expected: int * actual: int
    | TooManyCopies of definitionKey: string * count: int
    | EmptyCardPool

module internal CardsData =

    let private card key name attack defense level =
        { Key = key; Name = name; Attack = attack; Defense = defense; Level = level }

    let all =
        [ card "BasicInsect" "Basic Insect" 500 700 2
          card "BeaverWarrior" "Beaver Warrior" 1200 1500 4
          card "BigEye" "Big Eye" 1200 1000 4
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

module internal CardsLogic =

    let private deckSize = 40
    let private maxCopies = 3

    let fisherYatesShuffle (rng: System.Random) (items: 'a list) : 'a list =
        let arr = items |> List.toArray

        for i in arr.Length - 1 .. -1 .. 1 do
            let j = rng.Next(i + 1)
            let temp = arr.[i]
            arr.[i] <- arr.[j]
            arr.[j] <- temp

        arr |> Array.toList

    let instantiate (definition: CardDefinition) : Card =
        let baseCard =
            CardEffects.monsterCard
                definition.Name
                definition.Attack
                definition.Defense
                definition.Level

        match definition.Key with
        | "BigEye" -> { baseCard with resolveFlip = CardEffects.lookReorderResolveFlip 5 }
        | _ -> baseCard

    let validateEntries (entries: CardDefinition list) : Result<unit, DeckError> =
        let actual = entries.Length

        if actual <> deckSize then
            Error (WrongSize (deckSize, actual))
        else
            match
                entries
                |> List.countBy (fun definition -> definition.Key)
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
                fisherYatesShuffle rng expanded
                |> List.take deckSize

            selected
            |> List.map instantiate
            |> Ok

module Cards =
    let all = CardsData.all
    let instantiate = CardsLogic.instantiate
    let build = CardsLogic.build
    let buildRandom = CardsLogic.buildRandom
