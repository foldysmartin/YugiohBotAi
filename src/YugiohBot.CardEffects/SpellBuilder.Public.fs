namespace YugiohBot.CardEffects

open YugiohBot.Duel

[<NoEquality; NoComparison>]
type StatDraft = {
    name: string
    eligible: FieldMonster -> bool
    attackIncrease: int
    defenseIncrease: int
    attackDecrease: int
    defenseDecrease: int
}

[<NoEquality; NoComparison>]
type Draft =
    | FieldSpell of StatDraft
    | EquipSpell of StatDraft
