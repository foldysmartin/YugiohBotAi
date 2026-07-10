namespace YugiohBot.CardEffects

module SpellBuilder =
    let field name = SpellBuilderImpl.field name
    let equip name = SpellBuilderImpl.equip name
    let eligible predicate draft = SpellBuilderImpl.eligible predicate draft
    let increaseAttack amount draft = SpellBuilderImpl.increaseAttack amount draft
    let increaseDefense amount draft = SpellBuilderImpl.increaseDefense amount draft
    let decreaseAttack amount draft = SpellBuilderImpl.decreaseAttack amount draft
    let decreaseDefense amount draft = SpellBuilderImpl.decreaseDefense amount draft
    let build draft = SpellBuilderImpl.build draft
