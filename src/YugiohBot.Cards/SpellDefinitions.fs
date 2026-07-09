namespace YugiohBot.Cards

module internal SpellDefinitions =

    open YugiohBot.CardEffects
    open YugiohBot.CardEffects.Filters
    open YugiohBot.CardEffects.SpellBuilder
    open YugiohBot.Duel

    let forest () =
        field "Forest"
        |> eligible (anyOf [ hasType Insect; hasType Beast; hasType Plant; hasType BeastWarrior ])
        |> increaseAttack 200
        |> increaseDefense 200
        |> build

    let machineConversionFactory () =
        equip "Machine Conversion Factory"
        |> eligible (hasType Machine)
        |> increaseAttack 300
        |> increaseDefense 300
        |> build

    let wasteland () =
        field "Wasteland"
        |> eligible (anyOf [ hasType Dinosaur; hasType Zombie; hasType Rock ])
        |> increaseAttack 200
        |> increaseDefense 200
        |> build

    let powerOfKaishin () =
        equip "Power of Kaishin"
        |> eligible (hasType Aqua)
        |> increaseAttack 300
        |> increaseDefense 300
        |> build

    let raiseBodyHeat () =
        equip "Raise Body Heat"
        |> eligible (hasType Dinosaur)
        |> increaseAttack 300
        |> increaseDefense 300
        |> build

    let silverBowAndArrow () =
        equip "Silver Bow and Arrow"
        |> eligible (hasType Fairy)
        |> increaseAttack 300
        |> increaseDefense 300
        |> build

    let swordOfDarkDestruction () =
        equip "Sword of Dark Destruction"
        |> eligible (hasAttribute Dark)
        |> increaseAttack 400
        |> decreaseDefense 200
        |> build
