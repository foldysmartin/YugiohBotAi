namespace YugiohBot.CardEffects

open YugiohBot.Duel

/// <summary>Predicate selecting field monsters eligible for stat modifications.</summary>
/// <seealso cref="T:YugiohBot.Duel.FieldMonster"/>
type Eligible = FieldMonster -> bool

/// <summary>Stat modification applied by a buff layer to eligible monsters.</summary>
/// <seealso cref="M:YugiohBot.CardEffects.Spell.Field.withBuff(YugiohBot.CardEffects.Eligible,YugiohBot.CardEffects.Buff,YugiohBot.CardEffects.Spell.Field.T)"/>
/// <seealso cref="M:YugiohBot.CardEffects.Spell.Equip.withBuff(YugiohBot.CardEffects.Eligible,YugiohBot.CardEffects.Buff,YugiohBot.CardEffects.Spell.Equip.T)"/>
/// <seealso cref="M:YugiohBot.CardEffects.Monster.withBuff(YugiohBot.CardEffects.Eligible,YugiohBot.CardEffects.Buff,YugiohBot.CardEffects.Monster.T)"/>
type Buff =
    | IncreaseAttack of amount: int
    | IncreaseDefense of amount: int
    | DecreaseAttack of amount: int
    | DecreaseDefense of amount: int
