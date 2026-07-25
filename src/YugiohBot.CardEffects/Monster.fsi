namespace YugiohBot.CardEffects

open YugiohBot.Duel

/// <summary>Fluent builder for monster cards assembled from behaviour layers.</summary>
/// <remarks>
/// Created via <see cref="M:YugiohBot.CardEffects.Monster.create(System.String,System.Int32,System.Int32,System.Int32,YugiohBot.Duel.MonsterType,YugiohBot.Duel.Attribute)"/>
/// and materialized with <see cref="M:YugiohBot.CardEffects.Monster.build(YugiohBot.CardEffects.Monster.T)"/>.
/// Apply <see cref="M:YugiohBot.CardEffects.Monster.withBuff(YugiohBot.CardEffects.Filter,YugiohBot.CardEffects.Buff,YugiohBot.CardEffects.Monster.T)"/>
/// or hand-equip layers before flip or position-change layers in source for readability; effect layers are folded before buff layers at build time so continuous buffs wrap inner trigger effects.
/// </remarks>
module Monster =
    /// <summary>Opaque builder state for a monster card.</summary>
    [<NoEquality; NoComparison>]
    type T

    /// <summary>Starts a monster builder with the given printed stats.</summary>
    /// <param name="name">Printed card name.</param>
    /// <param name="level">Monster level.</param>
    /// <param name="atk">Printed attack points.</param>
    /// <param name="def">Printed defense points.</param>
    /// <param name="monsterType">Printed monster type.</param>
    /// <param name="attribute">Printed attribute.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.Monster.T"/> with no behaviour layers.</returns>
    /// <remarks>Delegates to internal monster builder implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.MonsterType"/>
    /// <seealso cref="T:YugiohBot.Duel.Attribute"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Monster.build(YugiohBot.CardEffects.Monster.T)"/>
    val create:
        string -> int -> int -> int -> MonsterType -> Attribute -> T

    /// <summary>Appends a continuous stat buff behaviour layer.</summary>
    /// <param name="filter">Filter selecting monsters that receive the buff.</param>
    /// <param name="buff">Stat modification to apply.</param>
    /// <param name="builder">Monster builder to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.Monster.T"/> with the buff layer appended.</returns>
    /// <remarks>Delegates to internal monster builder implementation. Multiple calls accumulate rules.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.Filter"/>
    /// <seealso cref="T:YugiohBot.CardEffects.Buff"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Filters.hasAttribute(YugiohBot.Duel.Attribute)"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Filters.hasType(YugiohBot.Duel.MonsterType)"/>
    val withBuff: Filter -> Buff -> T -> T

    /// <summary>Appends a flip-effect behaviour layer that resolves when the monster is flipped face-up.</summary>
    /// <param name="resolveFlip">Resolution function invoked on battle or manual flip.</param>
    /// <param name="builder">Monster builder to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.Monster.T"/> with the flip layer appended.</returns>
    /// <remarks>Delegates to internal monster builder implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Monster.withFlipLookReorder(System.Int32,YugiohBot.CardEffects.Monster.T)"/>
    val withFlip: (GameState -> Result<ActionResolution, GameError>) -> T -> T

    /// <summary>Appends a flip effect that reveals and reorders the top deck cards.</summary>
    /// <param name="lookCount">Maximum number of top deck cards to reveal.</param>
    /// <param name="builder">Monster builder to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.Monster.T"/> with the look-and-reorder flip layer appended.</returns>
    /// <remarks>Delegates to <see cref="M:YugiohBot.CardEffects.Monster.withFlip(Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Duel.GameState,Microsoft.FSharp.Core.FSharpResult{YugiohBot.Duel.ActionResolution,YugiohBot.Duel.GameError}},YugiohBot.CardEffects.Monster.T)"/> with internal look-reorder resolution.</remarks>
    val withFlipLookReorder: int -> T -> T

    /// <summary>Appends a behaviour layer triggered when the monster changes to face-up Attack Position.</summary>
    /// <param name="resolveChangeToAttack">Resolution function invoked after a flip summon or defense-to-attack position change.</param>
    /// <param name="builder">Monster builder to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.Monster.T"/> with the attack-position layer appended.</returns>
    /// <remarks>Delegates to internal monster builder implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.returnOneMatching(YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Duel.GameState)"/>
    val withChangeToAttack:
        (GameState -> Result<ActionResolution, GameError>) -> T -> T

    /// <summary>Appends a behaviour layer triggered when the monster changes to face-up Defense Position.</summary>
    /// <param name="resolveChangeToDefense">Resolution function invoked after an attack-to-defense position change.</param>
    /// <param name="builder">Monster builder to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.Monster.T"/> with the defense-position layer appended.</returns>
    /// <remarks>Delegates to internal monster builder implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.destroyOneMatching(Microsoft.FSharp.Core.FSharpOption{YugiohBot.CardEffects.FieldTargetFilter},YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Duel.GameState)"/>
    val withChangeToDefense:
        (GameState -> Result<ActionResolution, GameError>) -> T -> T

    /// <summary>
    /// Appends a hand-activation layer that places this monster into a spell/trap zone as an equip
    /// targeting monsters returned by <paramref name="filter"/>.
    /// </summary>
    /// <param name="filter">Monsters that may be equipped from hand activation.</param>
    /// <param name="builder">Monster builder to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.Monster.T"/> with the hand-equip layer appended.</returns>
    /// <remarks>
    /// Delegates to internal monster builder implementation.
    /// <c>canActivate</c> is true from the turn player's hand in Main Phase when
    /// <paramref name="filter"/> is non-empty and an empty spell/trap zone exists; false while this card is a field monster.
    /// On activation, prompts among filter results and emits an equip attachment event.
    /// </remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.Filter"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Monster.withOriginalAttackDefenseWhileEquipped(YugiohBot.CardEffects.Monster.T)"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Filters.hasName(System.String)"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Filters.controlledByActivePlayer"/>
    val withHandEquipTo: Filter -> T -> T

    /// <summary>
    /// Appends a continuous layer that applies this card's printed ATK/DEF as
    /// <see cref="T:YugiohBot.Duel.Modification.OriginalAttackDefense"/> while it is an active equip source.
    /// </summary>
    /// <param name="builder">Monster builder to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.Monster.T"/> with the original-stat equip layer appended.</returns>
    /// <remarks>
    /// Delegates to internal monster builder implementation.
    /// Removes the modification when this card leaves the field or unequips.
    /// </remarks>
    /// <seealso cref="M:YugiohBot.CardEffects.Monster.withHandEquipTo(YugiohBot.CardEffects.Filter,YugiohBot.CardEffects.Monster.T)"/>
    /// <seealso cref="T:YugiohBot.Duel.Modification"/>
    val withOriginalAttackDefenseWhileEquipped: T -> T

    /// <summary>
    /// Appends a layer that forbids normal summon and set from hand for this monster.
    /// </summary>
    /// <param name="builder">Monster builder to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.Monster.T"/> that cannot be normal summoned or set.</returns>
    /// <remarks>
    /// Delegates to internal monster builder implementation.
    /// Sets <c>canNormalSummon</c> and <c>canSet</c> to always return <c>false</c>.
    /// </remarks>
    /// <seealso cref="M:YugiohBot.CardEffects.Monster.withSpecialSummonByTributing(YugiohBot.CardEffects.Filter,YugiohBot.CardEffects.Monster.T)"/>
    val withCannotNormalSummonOrSet: T -> T

    /// <summary>
    /// Appends a special-summon-from-hand layer that tributes exactly one monster returned by
    /// <paramref name="filter"/>, then prompts for face-up summon position and destination zone.
    /// </summary>
    /// <param name="filter">Monsters legal as the single tribute for this special summon.</param>
    /// <param name="builder">Monster builder to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.Monster.T"/> with the special summon layer appended.</returns>
    /// <remarks>
    /// Delegates to internal monster builder implementation.
    /// <c>canSpecialSummon</c> is true when this card is in the turn player's hand,
    /// <paramref name="filter"/> is non-empty, and a destination monster zone exists after tributing one candidate.
    /// Does not consume or check the normal summon for the turn.
    /// </remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.Filter"/>
    /// <seealso cref="M:YugiohBot.Duel.GameAction.SpecialSummon"/>
    /// <seealso cref="M:YugiohBot.Duel.GameAction.SelectSummonPosition"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Monster.withCannotNormalSummonOrSet(YugiohBot.CardEffects.Monster.T)"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Filters.hasEquip(YugiohBot.CardEffects.EquipFilter)"/>
    val withSpecialSummonByTributing: Filter -> T -> T

    /// <summary>Materializes a monster builder into a playable <see cref="T:YugiohBot.Duel.Card"/>.</summary>
    /// <param name="builder">Completed monster builder.</param>
    /// <returns>A <see cref="T:YugiohBot.Duel.Card"/> with base effects and all appended behaviour layers.</returns>
    /// <remarks>Delegates to internal monster builder implementation.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.Monster.T"/>
    /// <seealso cref="T:YugiohBot.Duel.Card"/>
    val build: T -> Card
