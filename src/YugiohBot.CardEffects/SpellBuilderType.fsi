namespace YugiohBot.CardEffects

open YugiohBot.Duel

/// <summary>Mutable builder state for a stat-modifying spell card.</summary>
/// <remarks>Created via <see cref="M:YugiohBot.CardEffects.SpellBuilder.field(System.String)"/> or <see cref="M:YugiohBot.CardEffects.SpellBuilder.equip(System.String)"/> and refined before <see cref="M:YugiohBot.CardEffects.SpellBuilder.build(YugiohBot.CardEffects.Draft)"/>.</remarks>
[<NoEquality; NoComparison>]
type StatDraft = {
    /// <summary>Printed card name.</summary>
    name: string
    /// <summary>Predicate selecting eligible field monsters for stat changes.</summary>
    eligible: FieldMonster -> bool
    /// <summary>Attack points to add when the spell applies.</summary>
    attackIncrease: int
    /// <summary>Defense points to add when the spell applies.</summary>
    defenseIncrease: int
    /// <summary>Attack points to subtract when the spell applies.</summary>
    attackDecrease: int
    /// <summary>Defense points to subtract when the spell applies.</summary>
    defenseDecrease: int
}

/// <summary>Discriminator for field or equip spell drafts built with the spell builder.</summary>
/// <seealso cref="T:YugiohBot.CardEffects.StatDraft"/>
/// <seealso cref="M:YugiohBot.CardEffects.SpellBuilder.build(YugiohBot.CardEffects.Draft)"/>
[<NoEquality; NoComparison>]
type Draft =
    /// <summary>Continuous field spell draft.</summary>
    | FieldSpell of StatDraft
    /// <summary>Equip spell draft targeting a single monster.</summary>
    | EquipSpell of StatDraft
