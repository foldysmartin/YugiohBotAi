namespace YugiohBot.CardEffects

open YugiohBot.Duel

module CardEffects =
    /// <summary>Creates a generic monster card with standard summon and battle behavior.</summary>
    /// <param name="name">Printed card name.</param>
    /// <param name="attack">Printed attack points.</param>
    /// <param name="defense">Printed defense points.</param>
    /// <param name="level">Monster level.</param>
    /// <param name="monsterType">Printed monster type.</param>
    /// <param name="attribute">Printed attribute.</param>
    /// <returns>A playable <see cref="T:YugiohBot.Duel.Card"/> instance.</returns>
    /// <remarks>Delegates to internal card factory implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.MonsterType"/>
    /// <seealso cref="T:YugiohBot.Duel.Attribute"/>
    val monsterCard:
        string -> int -> int -> int -> MonsterType -> Attribute -> Card

    /// <summary>Creates the Blue Medicine normal spell card.</summary>
    /// <returns>A playable <see cref="T:YugiohBot.Duel.Card"/> instance.</returns>
    /// <remarks>Delegates to internal card factory implementation.</remarks>
    val blueMedicineCard: unit -> Card

    /// <summary>Creates the Mooyan Curry normal spell card.</summary>
    /// <returns>A playable <see cref="T:YugiohBot.Duel.Card"/> instance.</returns>
    /// <remarks>Delegates to internal card factory implementation.</remarks>
    val mooyanCurryCard: unit -> Card

    /// <summary>Creates the Shield and Sword normal spell card.</summary>
    /// <returns>A playable <see cref="T:YugiohBot.Duel.Card"/> instance.</returns>
    /// <remarks>Delegates to internal card factory implementation.</remarks>
    val shieldAndSwordCard: unit -> Card

    /// <summary>Resolves a flip effect that lets the player look at and reorder deck cards.</summary>
    /// <param name="lookCount">Number of top deck cards to reveal.</param>
    /// <param name="state">Current duel state.</param>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// </returns>
    /// <remarks>Delegates to internal flip-resolution implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    val lookReorderResolveFlip: int -> GameState -> Result<ActionResolution, GameError>
