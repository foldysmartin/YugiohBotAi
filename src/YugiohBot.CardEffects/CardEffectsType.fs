namespace YugiohBot.CardEffects

open YugiohBot.Duel

type Eligible = FieldMonster -> bool

type Buff =
    | IncreaseAttack of amount: int
    | IncreaseDefense of amount: int
    | DecreaseAttack of amount: int
    | DecreaseDefense of amount: int
