namespace YugiohBot.CardEffects

module internal DraftBuildImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let createBaseMonster name attack defense level monsterType attribute : Card =
        Cards.monsterCard name attack defense level monsterType attribute

    let createBaseFieldSpell (name: string) : Card =
        SpellCards.fieldSpellCard name SpellCards.defaultTriggerEffect SpellCards.noContinuousEffect

    let createBaseNormalSpell (name: string) : Card =
        SpellCards.normalSpellCard name SpellCards.defaultTriggerEffect SpellCards.noContinuousEffect

    let createBaseEquipSpell (name: string) : Card =
        EquipBaseImpl.createBaseEquipSpell name

    let createBaseSpell (name: string) (spellType: SpellType) : Card =
        match spellType with
        | SpellType.Field -> createBaseFieldSpell name
        | SpellType.Normal -> createBaseNormalSpell name
        | SpellType.Equip -> createBaseEquipSpell name

    let buildSpell (name: string) (spellType: SpellType) (applyBehaviours: (Card -> Card) list) : Card =
        let baseCard = createBaseSpell name spellType
        List.fold (|>) baseCard applyBehaviours

    let buildMonster
        (name: string)
        (level: int)
        (atk: int)
        (defense: int)
        (monsterType: MonsterType)
        (attribute: Attribute)
        (applyBehaviours: (Card -> Card) list)
        : Card =
        let baseCard = createBaseMonster name atk defense level monsterType attribute
        List.fold (|>) baseCard applyBehaviours
