namespace YugiohBot.CardEffects

module internal BuffBehaviourCore =

    open YugiohBot.Duel

    type BuffRule = {
        eligible: Eligible
        buff: Buff
    }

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

    let modificationEventsForRules
        (sourceCardId: CardId)
        (rules: BuffRule list)
        (monsters: FieldMonster list)
        : GameEvent list =
        rules
        |> List.collect (fun rule ->
            modificationEventsForRule sourceCardId rule.eligible rule.buff monsters)

    let removalEventsForSource (sourceCardId: CardId) (monsters: FieldMonster list) : GameEvent list =
        monsters |> List.map (fun fieldMonster -> ModificationRemoved (fieldMonster.Card.id, sourceCardId))

    let eligibleMonstersOnField (state: GameState) (eligible: Eligible) : FieldMonster list =
        state.Zones
        |> Map.toList
        |> List.collect (fun (_, zones) ->
            zones.MonsterZones |> List.choose id |> List.filter eligible)

    let private eligibleMonstersForRules (state: GameState) (rules: BuffRule list) : FieldMonster list =
        rules
        |> List.collect (fun rule -> eligibleMonstersOnField state rule.eligible)
        |> List.distinctBy (fun fieldMonster -> fieldMonster.Card.id)

    let private rulesFromLists (eligibles: Eligible list) (buffs: Buff list) : BuffRule list =
        List.map2 (fun eligible buff -> { eligible = eligible; buff = buff }) eligibles buffs

    let removeBuffsFromField
        (state: GameState)
        (sourceCardId: CardId)
        (eligibles: Eligible list)
        (buffs: Buff list)
        : GameEvent list =
        rulesFromLists eligibles buffs
        |> eligibleMonstersForRules state
        |> removalEventsForSource sourceCardId

    let appendRule (eligible: Eligible) (buff: Buff) (rules: BuffRule list) : BuffRule list =
        rules @ [ { eligible = eligible; buff = buff } ]
