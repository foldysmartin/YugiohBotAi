namespace YugiohBot.Cards

module internal SpellDefinitions =

    open YugiohBot.CardEffects
    open YugiohBot.CardEffects.Filters
    open YugiohBot.CardEffects.Spell
    open YugiohBot.Duel

    let private forestEligible =
        anyOf [ hasType Insect; hasType Beast; hasType Plant; hasType BeastWarrior ]

    let forest () =
        Field.create "Forest"
        |> Field.withBuff forestEligible (IncreaseAttack 200)
        |> Field.withBuff forestEligible (IncreaseDefense 200)
        |> Field.build

    let machineConversionFactory () =
        Equip.create "Machine Conversion Factory"
        |> Equip.withBuff (hasType Machine) (IncreaseAttack 300)
        |> Equip.withBuff (hasType Machine) (IncreaseDefense 300)
        |> Equip.build

    let private wastelandEligible =
        anyOf [ hasType Dinosaur; hasType Zombie; hasType Rock ]

    let wasteland () =
        Field.create "Wasteland"
        |> Field.withBuff wastelandEligible (IncreaseAttack 200)
        |> Field.withBuff wastelandEligible (IncreaseDefense 200)
        |> Field.build

    let powerOfKaishin () =
        Equip.create "Power of Kaishin"
        |> Equip.withBuff (hasType Aqua) (IncreaseAttack 300)
        |> Equip.withBuff (hasType Aqua) (IncreaseDefense 300)
        |> Equip.build

    let raiseBodyHeat () =
        Equip.create "Raise Body Heat"
        |> Equip.withBuff (hasType Dinosaur) (IncreaseAttack 300)
        |> Equip.withBuff (hasType Dinosaur) (IncreaseDefense 300)
        |> Equip.build

    let silverBowAndArrow () =
        Equip.create "Silver Bow and Arrow"
        |> Equip.withBuff (hasType Fairy) (IncreaseAttack 300)
        |> Equip.withBuff (hasType Fairy) (IncreaseDefense 300)
        |> Equip.build

    let swordOfDarkDestruction () =
        Equip.create "Sword of Dark Destruction"
        |> Equip.withBuff (hasAttribute Dark) (IncreaseAttack 400)
        |> Equip.withBuff (hasAttribute Dark) (DecreaseDefense 200)
        |> Equip.build

    let blueMedicine () =
        Normal.create "Blue Medicine"
        |> Normal.withLifeGainActivePlayer 400
        |> Normal.build

    let mooyanCurry () =
        Normal.create "Mooyan Curry"
        |> Normal.withLifeGainSelectedPlayer 200
        |> Normal.build

    let shieldAndSword () =
        Normal.create "Shield & Sword"
        |> Normal.withSwapAttackDefense
        |> Normal.build
