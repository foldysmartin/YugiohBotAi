namespace YugiohBot.CardEffects

open YugiohBot.Duel

type Filter = GameState -> FieldMonster list

type EquipFilter = GameState -> FieldSpellTrap list

type Buff =
    | IncreaseAttack of amount: int
    | IncreaseDefense of amount: int
    | DecreaseAttack of amount: int
    | DecreaseDefense of amount: int
