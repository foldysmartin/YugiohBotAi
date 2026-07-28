namespace YugiohBot.CardEffects

open YugiohBot.Board

open YugiohBot.Duel
/// <summary>Fluent builder for monster cards assembled from behaviour layers.</summary>
/// <remarks>
/// Created via <see cref="M:YugiohBot.CardEffects.Monster.create(System.String,System.Int32,System.Int32,System.Int32,YugiohBot.Board.MonsterType,YugiohBot.Board.Attribute)"/>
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
    /// <seealso cref="T:YugiohBot.Board.MonsterType"/>
    /// <seealso cref="T:YugiohBot.Board.Attribute"/>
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
    /// <seealso cref="M:YugiohBot.CardEffects.Filters.hasAttribute(YugiohBot.Board.Attribute)"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Filters.hasType(YugiohBot.Board.MonsterType)"/>
    val withBuff: Filter -> Buff -> T -> T

    /// <summary>Appends a flip-effect behaviour layer that resolves when the monster is flipped face-up.</summary>
    /// <param name="resolveFlip">
    /// Resolution function invoked on battle or manual flip; receives this card's
    /// <see cref="T:YugiohBot.Board.CardId"/> then the current <see cref="T:YugiohBot.Board.Board.BoardState"/>.
    /// </param>
    /// <param name="builder">Monster builder to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.Monster.T"/> with the flip layer appended.</returns>
    /// <remarks>
    /// Delegates to internal monster builder implementation.
    /// When <paramref name="resolveFlip"/> emits <c>LookedAtDeck</c> for this card as source, the layer also
    /// opens deck-reorder input for that look.
    /// </remarks>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.lookReorder(System.Int32,YugiohBot.Board.CardId,YugiohBot.Board.Board.BoardState)"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.drawForController(System.Int32,YugiohBot.Board.CardId,YugiohBot.Board.Board.BoardState)"/>
    val withFlip:
        (CardId -> Board.BoardState -> Result<ActionResolution, DuelError>) -> T -> T

    /// <summary>Timing for mandatory automatic monster trigger effects.</summary>
    /// <remarks>
    /// <see cref="F:YugiohBot.CardEffects.Monster.TriggerWhen.OnEnterEndPhase"/> maps to <c>EnterEndPhase</c> (Ep1).
    /// <see cref="F:YugiohBot.CardEffects.Monster.TriggerWhen.TurnEnd"/> maps to <c>TurnEnded</c> (after the board advances
    /// <c>PlayerTurn</c> / <c>TurnNumber</c>). Post-<c>TurnEnded</c> resolutions must be direct event folds only:
    /// no <see cref="F:YugiohBot.Duel.ActionResolution.AwaitingInput"/> and no chain links, else
    /// <see cref="F:YugiohBot.Duel.DuelError.IllegalTurnEndedTrigger"/>.
    /// </remarks>
    /// <seealso cref="M:YugiohBot.CardEffects.Monster.withTrigger(YugiohBot.CardEffects.Monster.TriggerWhen,Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Board.CardId,Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Board.Board.BoardState,Microsoft.FSharp.Core.FSharpResult{YugiohBot.Duel.ActionResolution,YugiohBot.Duel.DuelError}}},YugiohBot.CardEffects.Monster.T)"/>
    /// <seealso cref="F:YugiohBot.Duel.DuelError.IllegalTurnEndedTrigger"/>
    type TriggerWhen =
        /// <summary>Fires on <c>EnterEndPhase</c> for either player's field copy of this card.</summary>
        | OnEnterEndPhase
        /// <summary>Fires on <c>TurnEnded</c> for either player's field copy of this card.</summary>
        | TurnEnd

    /// <summary>
    /// Appends a mandatory automatic trigger layer for <paramref name="when_"/> (not a chain link).
    /// </summary>
    /// <param name="when_">When the trigger fires.</param>
    /// <param name="resolveTrigger">
    /// Resolution function; receives this card's <see cref="T:YugiohBot.Board.CardId"/> then the current
    /// <see cref="T:YugiohBot.Board.Board.BoardState"/>.
    /// </param>
    /// <param name="builder">Monster builder to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.Monster.T"/> with the trigger layer appended.</returns>
    /// <remarks>
    /// Delegates to internal monster builder implementation.
    /// For <see cref="F:YugiohBot.CardEffects.Monster.TriggerWhen.OnEnterEndPhase"/>, resolves when this card is on the field
    /// (either player) during <c>EnterEndPhase</c>.
    /// For <see cref="F:YugiohBot.CardEffects.Monster.TriggerWhen.TurnEnd"/>, resolves when this card is on the field
    /// (either player) after <c>TurnEnded</c> applies; must not request input or open a chain.
    /// </remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.Monster.TriggerWhen"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="F:YugiohBot.Duel.DuelError.IllegalTurnEndedTrigger"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.returnAllMatching(YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Board.CardId,YugiohBot.Board.Board.BoardState)"/>
    val withTrigger:
        TriggerWhen
            -> (CardId -> Board.BoardState -> Result<ActionResolution, DuelError>)
            -> T
            -> T

    /// <summary>Appends a behaviour layer triggered when the monster changes to face-up Attack Position.</summary>
    /// <param name="resolveChangeToAttack">
    /// Resolution function invoked after a flip summon or defense-to-attack position change; receives this card's
    /// <see cref="T:YugiohBot.Board.CardId"/> then the current <see cref="T:YugiohBot.Board.Board.BoardState"/>.
    /// </param>
    /// <param name="builder">Monster builder to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.Monster.T"/> with the attack-position layer appended.</returns>
    /// <remarks>Delegates to internal monster builder implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.DuelError"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.returnOneMatching(YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Board.CardId,YugiohBot.Board.Board.BoardState)"/>
    val withChangeToAttack:
        (CardId -> Board.BoardState -> Result<ActionResolution, DuelError>) -> T -> T

    /// <summary>Appends a behaviour layer triggered when the monster changes to face-up Defense Position.</summary>
    /// <param name="resolveChangeToDefense">
    /// Resolution function invoked after an attack-to-defense position change; receives this card's
    /// <see cref="T:YugiohBot.Board.CardId"/> then the current <see cref="T:YugiohBot.Board.Board.BoardState"/>.
    /// </param>
    /// <param name="builder">Monster builder to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.Monster.T"/> with the defense-position layer appended.</returns>
    /// <remarks>Delegates to internal monster builder implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.DuelError"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.destroyOneMatching(Microsoft.FSharp.Core.FSharpOption{YugiohBot.CardEffects.FieldTargetFilter},YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Board.CardId,YugiohBot.Board.Board.BoardState)"/>
    val withChangeToDefense:
        (CardId -> Board.BoardState -> Result<ActionResolution, DuelError>) -> T -> T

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
    /// <see cref="T:YugiohBot.Board.Modification.OriginalAttackDefense"/> while it is an active equip source.
    /// </summary>
    /// <param name="builder">Monster builder to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.Monster.T"/> with the original-stat equip layer appended.</returns>
    /// <remarks>
    /// Delegates to internal monster builder implementation.
    /// Removes the modification when this card leaves the field or unequips.
    /// </remarks>
    /// <seealso cref="M:YugiohBot.CardEffects.Monster.withHandEquipTo(YugiohBot.CardEffects.Filter,YugiohBot.CardEffects.Monster.T)"/>
    /// <seealso cref="T:YugiohBot.Board.Modification"/>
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
    /// <seealso cref="M:YugiohBot.Duel.Action.SpecialSummon"/>
    /// <seealso cref="M:YugiohBot.Duel.Action.SelectSummonPosition"/>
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
