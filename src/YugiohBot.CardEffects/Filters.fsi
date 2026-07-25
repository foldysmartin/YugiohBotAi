namespace YugiohBot.CardEffects

open YugiohBot.Duel

module Filters =
    /// <summary>
    /// Returns field monsters whose printed type matches <paramref name="monsterType"/>.
    /// </summary>
    /// <param name="monsterType">Expected <see cref="T:YugiohBot.Duel.MonsterType"/>.</param>
    /// <returns>A <see cref="T:YugiohBot.CardEffects.Filter"/> listing matching field monsters.</returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.MonsterType"/>
    /// <seealso cref="T:YugiohBot.CardEffects.Filter"/>
    val hasType: MonsterType -> Filter

    /// <summary>
    /// Returns field monsters whose printed attribute matches <paramref name="attribute"/>.
    /// </summary>
    /// <param name="attribute">Expected <see cref="T:YugiohBot.Duel.Attribute"/>.</param>
    /// <returns>A <see cref="T:YugiohBot.CardEffects.Filter"/> listing matching field monsters.</returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.Attribute"/>
    /// <seealso cref="T:YugiohBot.CardEffects.Filter"/>
    val hasAttribute: Attribute -> Filter

    /// <summary>
    /// Returns the union of monsters selected by any filter in the list, keyed by <see cref="T:YugiohBot.Duel.CardId"/>.
    /// </summary>
    /// <param name="filters">Candidate filters to combine.</param>
    /// <returns>A <see cref="T:YugiohBot.CardEffects.Filter"/> listing the union of matches.</returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="M:YugiohBot.CardEffects.Filters.allOf(Microsoft.FSharp.Collections.FSharpList{YugiohBot.CardEffects.Filter})"/>
    val anyOf: Filter list -> Filter

    /// <summary>
    /// Returns the intersection of monsters selected by every filter in the list, keyed by <see cref="T:YugiohBot.Duel.CardId"/>.
    /// </summary>
    /// <param name="filters">Candidate filters to combine.</param>
    /// <returns>A <see cref="T:YugiohBot.CardEffects.Filter"/> listing the intersection of matches.</returns>
    /// <remarks>Delegates to internal filter implementation. An empty list matches all field monsters.</remarks>
    /// <seealso cref="M:YugiohBot.CardEffects.Filters.anyOf(Microsoft.FSharp.Collections.FSharpList{YugiohBot.CardEffects.Filter})"/>
    val allOf: Filter list -> Filter

    /// <summary>Returns face-up field monsters.</summary>
    /// <returns>A <see cref="T:YugiohBot.CardEffects.Filter"/> listing face-up attack or defense monsters.</returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.Position"/>
    /// <seealso cref="T:YugiohBot.CardEffects.Filter"/>
    val faceUp: Filter

    /// <summary>
    /// Returns field monsters whose printed name equals <paramref name="name"/>.
    /// </summary>
    /// <param name="name">Expected printed card name.</param>
    /// <returns>A <see cref="T:YugiohBot.CardEffects.Filter"/> listing matching field monsters.</returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.Filter"/>
    val hasName: string -> Filter

    /// <summary>
    /// Returns monsters in the <see cref="P:YugiohBot.Duel.GameState.ActivePlayer"/>'s monster zones.
    /// </summary>
    /// <returns>A <see cref="T:YugiohBot.CardEffects.Filter"/> listing the active player's field monsters.</returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.CardEffects.Filter"/>
    val controlledByActivePlayer: Filter

    /// <summary>
    /// Returns card ids of monsters in the opponent of <see cref="P:YugiohBot.Duel.GameState.ActivePlayer"/>'s monster zones.
    /// </summary>
    /// <returns>
    /// A <see cref="T:YugiohBot.CardEffects.FieldTargetFilter"/> listing opponent monster-zone targets.
    /// The effect-source <see cref="T:YugiohBot.Duel.CardId"/> argument is ignored.
    /// </returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.FieldTargetFilter"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.returnOneMatching(YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Duel.GameState)"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.destroyOneMatching(Microsoft.FSharp.Core.FSharpOption{YugiohBot.CardEffects.FieldTargetFilter},YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Duel.GameState)"/>
    val opponentMonster: FieldTargetFilter

    /// <summary>
    /// Returns field monsters that have at least one equip matching <paramref name="equipFilter"/>.
    /// </summary>
    /// <param name="equipFilter">Equip attachment predicate.</param>
    /// <returns>A <see cref="T:YugiohBot.CardEffects.Filter"/> listing monsters with a matching equip.</returns>
    /// <remarks>Delegates to internal filter implementation. Matching uses each equip's <c>EquippedTo</c> card id.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.EquipFilter"/>
    /// <seealso cref="T:YugiohBot.CardEffects.Filter"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Filters.equipHasName(System.String)"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Filters.turnsSinceActivatedAtLeast(System.Int32)"/>
    val hasEquip: EquipFilter -> Filter

    /// <summary>
    /// Returns spell/trap zone occupants whose printed name equals <paramref name="name"/>.
    /// </summary>
    /// <param name="name">Expected printed card name.</param>
    /// <returns>An <see cref="T:YugiohBot.CardEffects.EquipFilter"/> listing matching field spell/traps.</returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.EquipFilter"/>
    val equipHasName: string -> EquipFilter

    /// <summary>
    /// Returns equips whose your-turn count since activation is at least <paramref name="minimum"/> (rule B).
    /// </summary>
    /// <param name="minimum">Inclusive minimum controller-turn count after activation.</param>
    /// <returns>An <see cref="T:YugiohBot.CardEffects.EquipFilter"/> listing matching field spell/traps.</returns>
    /// <remarks>
    /// Delegates to internal filter implementation.
    /// Count is the number of turns strictly after <c>ActivatedOnTurn</c> whose turn player was the equip controller
    /// (owner of the spell/trap or field zone containing the equip). Missing <c>ActivatedOnTurn</c> never matches.
    /// </remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.EquipFilter"/>
    /// <seealso cref="T:YugiohBot.Duel.FieldSpellTrap"/>
    val turnsSinceActivatedAtLeast: int -> EquipFilter

    /// <summary>Equip-filter combinators (intersection/union by card id).</summary>
    module Equip =
        /// <summary>
        /// Returns the intersection of equips selected by every filter in the list, keyed by <see cref="T:YugiohBot.Duel.CardId"/>.
        /// </summary>
        /// <param name="filters">Candidate equip filters to combine.</param>
        /// <returns>An <see cref="T:YugiohBot.CardEffects.EquipFilter"/> listing the intersection of matches.</returns>
        /// <remarks>Delegates to internal filter implementation. An empty list matches all field spell/traps.</remarks>
        /// <seealso cref="M:YugiohBot.CardEffects.Filters.Equip.anyOf(Microsoft.FSharp.Collections.FSharpList{YugiohBot.CardEffects.EquipFilter})"/>
        val allOf: EquipFilter list -> EquipFilter

        /// <summary>
        /// Returns the union of equips selected by any filter in the list, keyed by <see cref="T:YugiohBot.Duel.CardId"/>.
        /// </summary>
        /// <param name="filters">Candidate equip filters to combine.</param>
        /// <returns>An <see cref="T:YugiohBot.CardEffects.EquipFilter"/> listing the union of matches.</returns>
        /// <remarks>Delegates to internal filter implementation.</remarks>
        /// <seealso cref="M:YugiohBot.CardEffects.Filters.Equip.allOf(Microsoft.FSharp.Collections.FSharpList{YugiohBot.CardEffects.EquipFilter})"/>
        val anyOf: EquipFilter list -> EquipFilter
