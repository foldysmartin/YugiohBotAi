namespace YugiohBot.CardEffects

open YugiohBot.Duel

/// <summary>Fluent builder state for a spell card assembled from behaviour layers.</summary>
/// <remarks>Created via <see cref="M:YugiohBot.CardEffects.SpellDraft.field(System.String)"/>, <see cref="M:YugiohBot.CardEffects.SpellDraft.equip(System.String)"/>, or <see cref="M:YugiohBot.CardEffects.SpellDraft.normal(System.String)"/> and materialized with <see cref="M:YugiohBot.CardEffects.SpellDraft.build(YugiohBot.CardEffects.SpellDraft)"/>.</remarks>
[<NoEquality; NoComparison>]
type SpellDraft = {
    /// <summary>Printed card name.</summary>
    name: string
    /// <summary>Spell category determining base card hooks.</summary>
    /// <seealso cref="T:YugiohBot.Duel.SpellType"/>
    spellType: SpellType
    /// <summary>Ordered behaviour layers applied after the base card is created.</summary>
    /// <seealso cref="T:YugiohBot.Duel.Card"/>
    applyBehaviours: (Card -> Card) list
}

module SpellDraft =
    /// <summary>Starts a field spell draft with the given card name.</summary>
    /// <param name="name">Printed card name.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.SpellDraft"/> with no behaviour layers.</returns>
    /// <remarks>Delegates to internal spell draft implementation.</remarks>
    /// <seealso cref="M:YugiohBot.CardEffects.SpellDraft.build(YugiohBot.CardEffects.SpellDraft)"/>
    val field: string -> SpellDraft

    /// <summary>Starts an equip spell draft with the given card name.</summary>
    /// <param name="name">Printed card name.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.SpellDraft"/> with no behaviour layers.</returns>
    /// <remarks>Delegates to internal spell draft implementation.</remarks>
    /// <seealso cref="M:YugiohBot.CardEffects.SpellDraft.build(YugiohBot.CardEffects.SpellDraft)"/>
    val equip: string -> SpellDraft

    /// <summary>Starts a normal spell draft with the given card name.</summary>
    /// <param name="name">Printed card name.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.SpellDraft"/> with no behaviour layers.</returns>
    /// <remarks>Delegates to internal spell draft implementation.</remarks>
    /// <seealso cref="M:YugiohBot.CardEffects.SpellDraft.build(YugiohBot.CardEffects.SpellDraft)"/>
    val normal: string -> SpellDraft

    /// <summary>Appends a stat buff behaviour layer to a field or equip spell draft.</summary>
    /// <param name="eligible">Predicate selecting monsters that receive the buff.</param>
    /// <param name="buff">Stat modification to apply.</param>
    /// <param name="draft">Spell draft to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.SpellDraft"/> with the buff layer appended.</returns>
    /// <remarks>Delegates to internal spell draft implementation. Multiple calls accumulate rules.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.Eligible"/>
    /// <seealso cref="T:YugiohBot.CardEffects.Buff"/>
    val buff: Eligible -> Buff -> SpellDraft -> SpellDraft

    /// <summary>Appends a life-gain behaviour layer that heals the active player on activation.</summary>
    /// <param name="amount">Life points to gain.</param>
    /// <param name="draft">Normal spell draft to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.SpellDraft"/> with the life-gain layer appended.</returns>
    /// <remarks>Delegates to internal spell draft implementation. Applies only to normal spells.</remarks>
    /// <seealso cref="M:YugiohBot.CardEffects.SpellDraft.build(YugiohBot.CardEffects.SpellDraft)"/>
    val lifeGainActivePlayer: int -> SpellDraft -> SpellDraft

    /// <summary>Appends a life-gain behaviour layer that prompts for a player target on activation.</summary>
    /// <param name="amount">Life points to gain for the selected player.</param>
    /// <param name="draft">Normal spell draft to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.SpellDraft"/> with the life-gain layer appended.</returns>
    /// <remarks>Delegates to internal spell draft implementation. Applies only to normal spells.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.GameAction"/>
    /// <seealso cref="M:YugiohBot.CardEffects.SpellDraft.build(YugiohBot.CardEffects.SpellDraft)"/>
    val lifeGainSelectedPlayer: int -> SpellDraft -> SpellDraft

    /// <summary>Appends a swap-attack-and-defense behaviour layer for face-up field monsters.</summary>
    /// <param name="draft">Normal spell draft to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.SpellDraft"/> with the swap layer appended.</returns>
    /// <remarks>Delegates to internal spell draft implementation. Modifications are removed at turn end.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.Modification"/>
    /// <seealso cref="M:YugiohBot.CardEffects.SpellDraft.build(YugiohBot.CardEffects.SpellDraft)"/>
    val swapAttackDefense: SpellDraft -> SpellDraft

    /// <summary>Materializes a spell draft into a playable <see cref="T:YugiohBot.Duel.Card"/>.</summary>
    /// <param name="draft">Completed spell draft.</param>
    /// <returns>A <see cref="T:YugiohBot.Duel.Card"/> with base hooks and all appended behaviour layers.</returns>
    /// <remarks>Delegates to internal spell draft implementation.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.SpellDraft"/>
    /// <seealso cref="T:YugiohBot.Duel.Card"/>
    val build: SpellDraft -> Card
