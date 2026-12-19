namespace YugiohBot.CardEffects

open YugiohBot.Board

open YugiohBot.Duel
module Filters =
    let hasType monsterType = FiltersImpl.hasType monsterType
    let hasAttribute attribute = FiltersImpl.hasAttribute attribute
    let anyOf filters = FiltersImpl.anyOf filters
    let allOf filters = FiltersImpl.allOf filters
    let faceUp = FiltersImpl.faceUp
    let hasName name = FiltersImpl.hasName name
    let controlledByActivePlayer = FiltersImpl.controlledByActivePlayer
    let opponentMonster = FiltersImpl.opponentMonster
    let monster = FiltersImpl.monster
    let self = FiltersImpl.self
    let destroyedByBattle = FiltersImpl.destroyedByBattle

    module Field =
        let faceUp = FiltersImpl.Field.faceUp
        let faceDown = FiltersImpl.Field.faceDown
        let isTrap = FiltersImpl.Field.isTrap
        let inSpellTrapZone = FiltersImpl.Field.inSpellTrapZone
        let controlledByActivePlayer = FiltersImpl.Field.controlledByActivePlayer
        let allOf filters = FiltersImpl.Field.allOf filters
        let anyOf filters = FiltersImpl.Field.anyOf filters
        let excluding excluded filter = FiltersImpl.Field.excluding excluded filter

    let hasEquip equipFilter = FiltersImpl.hasEquip equipFilter
    let hasNoEquip equipFilter = FiltersImpl.hasNoEquip equipFilter
    let equipHasName name = FiltersImpl.equipHasName name
    let turnsSinceActivatedAtLeast minimum = FiltersImpl.turnsSinceActivatedAtLeast minimum

    module Equip =
        let allOf filters = FiltersImpl.equipAllOf filters
        let anyOf filters = FiltersImpl.equipAnyOf filters
