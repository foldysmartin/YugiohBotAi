namespace YugiohBot.CardData

module internal Cards =

    open YugiohBot.Duel

    let monsterCard name attack defense level : Card =
        {
            id = System.Guid.NewGuid()
            info = CardInfo.Monster (name, attack, defense, level)
            actions = fun _ -> []
            apply = fun state _ -> Ok state
        }
