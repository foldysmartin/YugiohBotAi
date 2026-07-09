namespace YugiohBot.CardEffects

open YugiohBot.Duel

module SpellBuilder =
    let field = SpellBuilderImpl.field
    let equip = SpellBuilderImpl.equip
    let eligible = SpellBuilderImpl.eligible
    let increaseAttack = SpellBuilderImpl.increaseAttack
    let increaseDefense = SpellBuilderImpl.increaseDefense
    let decreaseAttack = SpellBuilderImpl.decreaseAttack
    let decreaseDefense = SpellBuilderImpl.decreaseDefense
    let build = SpellBuilderImpl.build
