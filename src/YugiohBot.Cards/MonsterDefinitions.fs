namespace YugiohBot.Cards

module internal MonsterDefinitions =

    open YugiohBot.CardEffects
    open YugiohBot.CardEffects.Filters
    open YugiohBot.CardEffects.MonsterDraft
    open YugiohBot.Duel

    let vanilla (definition: CardDefinition) : Card =
        match definition with
        | CardDefinition.Monster monster ->
            MonsterDraft.monster
                monster.Name
                monster.Level
                monster.Attack
                monster.Defense
                monster.MonsterType
                monster.Attribute
            |> MonsterDraft.build
        | CardDefinition.Spell _ -> failwith "Expected monster definition for vanilla"

    let bladefly () =
        MonsterDraft.monster "Bladefly" 2 600 350 Insect Wind
        |> MonsterDraft.buff (hasAttribute Wind) (IncreaseAttack 500)
        |> MonsterDraft.buff (hasAttribute Earth) (DecreaseAttack 400)
        |> MonsterDraft.build

    let bigEye () =
        MonsterDraft.monster "Big Eye" 4 1200 1000 Fiend Dark
        |> MonsterDraft.onFlipLookReorder 5
        |> MonsterDraft.build
