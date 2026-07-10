namespace YugiohBot.CardEffects

open YugiohBot.Duel

module Filters =
    let hasType monsterType fieldMonster = FiltersImpl.hasType monsterType fieldMonster
    let hasAttribute attribute fieldMonster = FiltersImpl.hasAttribute attribute fieldMonster
    let anyOf predicates fieldMonster = FiltersImpl.anyOf predicates fieldMonster
    let allOf predicates fieldMonster = FiltersImpl.allOf predicates fieldMonster
    let faceUp fieldMonster = FiltersImpl.faceUp fieldMonster
