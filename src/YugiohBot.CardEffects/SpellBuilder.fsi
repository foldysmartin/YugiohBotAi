namespace YugiohBot.CardEffects

open YugiohBot.Duel

module SpellBuilder =
    /// <summary>Starts a field spell draft with the given card name.</summary>
    /// <param name="name">Printed card name.</param>
    /// <returns>A <see cref="T:YugiohBot.CardEffects.Draft"/> wrapping a new <see cref="T:YugiohBot.CardEffects.StatDraft"/>.</returns>
    /// <remarks>Delegates to internal spell builder implementation.</remarks>
    /// <seealso cref="M:YugiohBot.CardEffects.SpellBuilder.build(YugiohBot.CardEffects.Draft)"/>
    val field: string -> Draft

    /// <summary>Starts an equip spell draft with the given card name.</summary>
    /// <param name="name">Printed card name.</param>
    /// <returns>A <see cref="T:YugiohBot.CardEffects.Draft"/> wrapping a new <see cref="T:YugiohBot.CardEffects.StatDraft"/>.</returns>
    /// <remarks>Delegates to internal spell builder implementation.</remarks>
    /// <seealso cref="M:YugiohBot.CardEffects.SpellBuilder.build(YugiohBot.CardEffects.Draft)"/>
    val equip: string -> Draft

    /// <summary>Sets the eligibility predicate on a spell draft.</summary>
    /// <param name="predicate">Returns <c>true</c> for field monsters that should receive stat changes.</param>
    /// <param name="draft">Draft to refine.</param>
    /// <returns>Updated <see cref="T:YugiohBot.CardEffects.Draft"/>.</returns>
    /// <remarks>Delegates to internal spell builder implementation.</remarks>
    /// <seealso cref="M:YugiohBot.CardEffects.SpellBuilder.build(YugiohBot.CardEffects.Draft)"/>
    val eligible: (FieldMonster -> bool) -> Draft -> Draft

    /// <summary>Adds attack increase to a spell draft.</summary>
    /// <param name="amount">Attack points to add.</param>
    /// <param name="draft">Draft to refine.</param>
    /// <returns>Updated <see cref="T:YugiohBot.CardEffects.Draft"/>.</returns>
    /// <remarks>Delegates to internal spell builder implementation.</remarks>
    val increaseAttack: int -> Draft -> Draft

    /// <summary>Adds defense increase to a spell draft.</summary>
    /// <param name="amount">Defense points to add.</param>
    /// <param name="draft">Draft to refine.</param>
    /// <returns>Updated <see cref="T:YugiohBot.CardEffects.Draft"/>.</returns>
    /// <remarks>Delegates to internal spell builder implementation.</remarks>
    val increaseDefense: int -> Draft -> Draft

    /// <summary>Adds attack decrease to a spell draft.</summary>
    /// <param name="amount">Attack points to subtract.</param>
    /// <param name="draft">Draft to refine.</param>
    /// <returns>Updated <see cref="T:YugiohBot.CardEffects.Draft"/>.</returns>
    /// <remarks>Delegates to internal spell builder implementation.</remarks>
    val decreaseAttack: int -> Draft -> Draft

    /// <summary>Adds defense decrease to a spell draft.</summary>
    /// <param name="amount">Defense points to subtract.</param>
    /// <param name="draft">Draft to refine.</param>
    /// <returns>Updated <see cref="T:YugiohBot.CardEffects.Draft"/>.</returns>
    /// <remarks>Delegates to internal spell builder implementation.</remarks>
    val decreaseDefense: int -> Draft -> Draft

    /// <summary>Materializes a spell draft into a playable <see cref="T:YugiohBot.Duel.Card"/>.</summary>
    /// <param name="draft">Completed spell draft.</param>
    /// <returns>A <see cref="T:YugiohBot.Duel.Card"/> with activation, destroy, and continuous-effect behavior.</returns>
    /// <remarks>Delegates to internal spell builder implementation.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.StatDraft"/>
    /// <seealso cref="T:YugiohBot.Duel.Card"/>
    val build: Draft -> Card
