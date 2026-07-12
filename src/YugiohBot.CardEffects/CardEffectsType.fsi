namespace YugiohBot.CardEffects

open YugiohBot.Duel

/// <summary>Predicate selecting field monsters eligible for stat modifications.</summary>
/// <seealso cref="T:YugiohBot.Duel.FieldMonster"/>
type Eligible = FieldMonster -> bool

/// <summary>Stat modification applied by a buff layer to eligible monsters.</summary>
/// <seealso cref="M:YugiohBot.CardEffects.SpellDraft.buff(YugiohBot.CardEffects.Eligible,YugiohBot.CardEffects.Buff,YugiohBot.CardEffects.SpellDraft)"/>
/// <seealso cref="M:YugiohBot.CardEffects.MonsterDraft.buff(YugiohBot.CardEffects.Eligible,YugiohBot.CardEffects.Buff,YugiohBot.CardEffects.MonsterDraft)"/>
type Buff =
    | IncreaseAttack of amount: int
    | IncreaseDefense of amount: int
    | DecreaseAttack of amount: int
    | DecreaseDefense of amount: int
