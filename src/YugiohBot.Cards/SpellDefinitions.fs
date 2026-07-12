namespace YugiohBot.Cards

module internal SpellDefinitions =

    open YugiohBot.CardEffects
    open YugiohBot.CardEffects.Filters
    open YugiohBot.CardEffects.SpellDraft
    open YugiohBot.Duel

    let private forestEligible =
        anyOf [ hasType Insect; hasType Beast; hasType Plant; hasType BeastWarrior ]

    let forest () =
        field "Forest"
        |> buff forestEligible (IncreaseAttack 200)
        |> buff forestEligible (IncreaseDefense 200)
        |> build

    let machineConversionFactory () =
        equip "Machine Conversion Factory"
        |> buff (hasType Machine) (IncreaseAttack 300)
        |> buff (hasType Machine) (IncreaseDefense 300)
        |> build

    let private wastelandEligible =
        anyOf [ hasType Dinosaur; hasType Zombie; hasType Rock ]

    let wasteland () =
        field "Wasteland"
        |> buff wastelandEligible (IncreaseAttack 200)
        |> buff wastelandEligible (IncreaseDefense 200)
        |> build

    let powerOfKaishin () =
        equip "Power of Kaishin"
        |> buff (hasType Aqua) (IncreaseAttack 300)
        |> buff (hasType Aqua) (IncreaseDefense 300)
        |> build

    let raiseBodyHeat () =
        equip "Raise Body Heat"
        |> buff (hasType Dinosaur) (IncreaseAttack 300)
        |> buff (hasType Dinosaur) (IncreaseDefense 300)
        |> build

    let silverBowAndArrow () =
        equip "Silver Bow and Arrow"
        |> buff (hasType Fairy) (IncreaseAttack 300)
        |> buff (hasType Fairy) (IncreaseDefense 300)
        |> build

    let swordOfDarkDestruction () =
        equip "Sword of Dark Destruction"
        |> buff (hasAttribute Dark) (IncreaseAttack 400)
        |> buff (hasAttribute Dark) (DecreaseDefense 200)
        |> build

    let blueMedicine () =
        normal "Blue Medicine"
        |> lifeGainActivePlayer 400
        |> build

    let mooyanCurry () =
        normal "Mooyan Curry"
        |> lifeGainSelectedPlayer 200
        |> build

    let shieldAndSword () =
        normal "Shield & Sword"
        |> swapAttackDefense
        |> build
