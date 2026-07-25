namespace YugiohBot.Cards

module internal TrapDefinitions =

    open YugiohBot.CardEffects.Trap

    let justDesserts () =
        Normal.create "Just Desserts"
        |> Normal.withDamagePerOpponentMonster 500
        |> Normal.build
