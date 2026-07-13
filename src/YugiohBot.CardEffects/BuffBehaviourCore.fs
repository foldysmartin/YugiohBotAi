namespace YugiohBot.CardEffects

module internal BuffBehaviourCore =

    open YugiohBot.Duel

    let modificationSource = function
        | AttackIncrease (_, source)
        | AttackDecrease (_, source)
        | DefenseIncrease (_, source)
        | DefenseDecrease (_, source)
        | SwapAttackAndDefense source -> source

    let private modificationForBuff (sourceCardId: CardId) (buff: Buff) (monsterCardId: CardId) =
        match buff with
        | IncreaseAttack amount -> [ ModificationApplied (monsterCardId, AttackIncrease (amount, sourceCardId)) ]
        | IncreaseDefense amount -> [ ModificationApplied (monsterCardId, DefenseIncrease (amount, sourceCardId)) ]
        | DecreaseAttack amount -> [ ModificationApplied (monsterCardId, AttackDecrease (amount, sourceCardId)) ]
        | DecreaseDefense amount -> [ ModificationApplied (monsterCardId, DefenseDecrease (amount, sourceCardId)) ]

    let modificationEventsForRule
        (sourceCardId: CardId)
        (eligible: Eligible)
        (buff: Buff)
        (monsters: FieldMonster list)
        : GameEvent list =
        monsters
        |> List.filter eligible
        |> List.collect (fun fieldMonster ->
            modificationForBuff sourceCardId buff fieldMonster.Card.id)

    let removalEventsForSource (sourceCardId: CardId) (monsters: FieldMonster list) : GameEvent list =
        monsters |> List.map (fun fieldMonster -> ModificationRemoved (fieldMonster.Card.id, sourceCardId))

    let eligibleMonstersOnField (state: GameState) (eligible: Eligible) : FieldMonster list =
        state.Zones
        |> Map.toList
        |> List.collect (fun (_, zones) ->
            zones.MonsterZones |> List.choose id |> List.filter eligible)

    let faceUpMonstersOnField (state: GameState) : FieldMonster list =
        state.Zones
        |> Map.toList
        |> List.collect (fun (_, zones) ->
            zones.MonsterZones
            |> List.choose id
            |> List.filter FiltersImpl.faceUp)

    let monstersWithModificationsFrom (sourceCardId: CardId) (monsters: FieldMonster list) : FieldMonster list =
        monsters
        |> List.filter (fun fieldMonster ->
            fieldMonster.Modifications
            |> List.exists (fun modification -> modificationSource modification = sourceCardId))
