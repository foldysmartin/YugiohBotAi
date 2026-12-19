namespace YugiohBot.CardEffects

open YugiohBot.Board

open YugiohBot.Duel
module Filters =
    /// <summary>
    /// Returns field monsters whose printed type matches <paramref name="monsterType"/>.
    /// </summary>
    /// <param name="monsterType">Expected <see cref="T:YugiohBot.Board.MonsterType"/>.</param>
    /// <returns>A <see cref="T:YugiohBot.CardEffects.Filter"/> listing matching field monsters.</returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Board.MonsterType"/>
    /// <seealso cref="T:YugiohBot.CardEffects.Filter"/>
    val hasType: MonsterType -> Filter

    /// <summary>
    /// Returns field monsters whose printed attribute matches <paramref name="attribute"/>.
    /// </summary>
    /// <param name="attribute">Expected <see cref="T:YugiohBot.Board.Attribute"/>.</param>
    /// <returns>A <see cref="T:YugiohBot.CardEffects.Filter"/> listing matching field monsters.</returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Board.Attribute"/>
    /// <seealso cref="T:YugiohBot.CardEffects.Filter"/>
    val hasAttribute: Attribute -> Filter

    /// <summary>
    /// Returns the union of monsters selected by any filter in the list, keyed by <see cref="T:YugiohBot.Board.CardId"/>.
    /// </summary>
    /// <param name="filters">Candidate filters to combine.</param>
    /// <returns>A <see cref="T:YugiohBot.CardEffects.Filter"/> listing the union of matches.</returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="M:YugiohBot.CardEffects.Filters.allOf(Microsoft.FSharp.Collections.FSharpList{YugiohBot.CardEffects.Filter})"/>
    val anyOf: Filter list -> Filter

    /// <summary>
    /// Returns the intersection of monsters selected by every filter in the list, keyed by <see cref="T:YugiohBot.Board.CardId"/>.
    /// </summary>
    /// <param name="filters">Candidate filters to combine.</param>
    /// <returns>A <see cref="T:YugiohBot.CardEffects.Filter"/> listing the intersection of matches.</returns>
    /// <remarks>Delegates to internal filter implementation. An empty list matches all field monsters.</remarks>
    /// <seealso cref="M:YugiohBot.CardEffects.Filters.anyOf(Microsoft.FSharp.Collections.FSharpList{YugiohBot.CardEffects.Filter})"/>
    val allOf: Filter list -> Filter

    /// <summary>Returns face-up field monsters.</summary>
    /// <returns>A <see cref="T:YugiohBot.CardEffects.Filter"/> listing face-up attack or defense monsters.</returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Board.Position"/>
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
    /// Returns monsters in the <see cref="P:YugiohBot.Board.Board.BoardState.PlayerTurn"/>'s monster zones.
    /// </summary>
    /// <returns>A <see cref="T:YugiohBot.CardEffects.Filter"/> listing the turn player's field monsters.</returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
    /// <seealso cref="T:YugiohBot.CardEffects.Filter"/>
    val controlledByActivePlayer: Filter

    /// <summary>
    /// Returns card ids of monsters in the opponent of <see cref="P:YugiohBot.Board.Board.BoardState.PlayerTurn"/>'s monster zones.
    /// </summary>
    /// <returns>
    /// A <see cref="T:YugiohBot.CardEffects.FieldTargetFilter"/> listing opponent monster-zone targets.
    /// The effect-source <see cref="T:YugiohBot.Board.CardId"/> argument is ignored.
    /// </returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.FieldTargetFilter"/>
    /// <seealso cref="P:YugiohBot.CardEffects.Filters.monster"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.returnOneMatching(YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Board.CardId,YugiohBot.Board.Board.BoardState)"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.destroyOneMatching(Microsoft.FSharp.Core.FSharpOption{YugiohBot.CardEffects.FieldTargetFilter},YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Board.CardId,YugiohBot.Board.Board.BoardState)"/>
    val opponentMonster: FieldTargetFilter

    /// <summary>
    /// Returns card ids of monsters in either player's monster zones (including the effect source).
    /// </summary>
    /// <returns>
    /// A <see cref="T:YugiohBot.CardEffects.FieldTargetFilter"/> listing all monster-zone targets.
    /// The effect-source <see cref="T:YugiohBot.Board.CardId"/> argument is ignored.
    /// </returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.FieldTargetFilter"/>
    /// <seealso cref="P:YugiohBot.CardEffects.Filters.opponentMonster"/>
    /// <seealso cref="P:YugiohBot.CardEffects.Filters.self"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.destroyOneMatching(Microsoft.FSharp.Core.FSharpOption{YugiohBot.CardEffects.FieldTargetFilter},YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Board.CardId,YugiohBot.Board.Board.BoardState)"/>
    val monster: FieldTargetFilter

    /// <summary>
    /// Returns the effect-source <see cref="T:YugiohBot.Board.CardId"/> when that card is on the field.
    /// </summary>
    /// <returns>
    /// A <see cref="T:YugiohBot.CardEffects.FieldTargetFilter"/> that yields the source id if present on the field,
    /// otherwise an empty list.
    /// </returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.FieldTargetFilter"/>
    /// <seealso cref="P:YugiohBot.CardEffects.Filters.monster"/>
    /// <seealso cref="P:YugiohBot.CardEffects.Filters.Field.faceUp"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.returnAllMatching(YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Board.CardId,YugiohBot.Board.Board.BoardState)"/>
    val self: FieldTargetFilter

    /// <summary>
    /// Returns card ids of the monsters the current Damage Step will destroy by battle.
    /// </summary>
    /// <returns>
    /// A <see cref="T:YugiohBot.CardEffects.FieldTargetFilter"/> listing the monsters marked at damage calculation
    /// while the phase is <see cref="F:YugiohBot.Board.DamageTiming.AfterDamageCalculation"/>, when a battle flip
    /// effect resolves; an empty list at any other time.
    /// The effect-source <see cref="T:YugiohBot.Board.CardId"/> argument is ignored.
    /// </returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.FieldTargetFilter"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Filters.Field.excluding(YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.CardEffects.FieldTargetFilter)"/>
    val destroyedByBattle: FieldTargetFilter

    /// <summary>Field-target filter atoms and combinators for spell/trap and position matching.</summary>
    /// <remarks>
    /// Nested to avoid colliding with monster-only <see cref="T:YugiohBot.CardEffects.Filter"/>
    /// <c>faceUp</c>/<c>anyOf</c>/<c>allOf</c> used by buff layers.
    /// </remarks>
    module Field =
        /// <summary>
        /// Returns card ids of face-up monsters and face-up spell/trap or field-zone cards.
        /// </summary>
        /// <returns>
        /// A <see cref="T:YugiohBot.CardEffects.FieldTargetFilter"/> listing face-up field targets.
        /// The effect-source <see cref="T:YugiohBot.Board.CardId"/> argument is ignored.
        /// </returns>
        /// <remarks>Delegates to internal filter implementation.</remarks>
        /// <seealso cref="T:YugiohBot.CardEffects.FieldTargetFilter"/>
        /// <seealso cref="P:YugiohBot.CardEffects.Filters.Field.faceDown"/>
        val faceUp: FieldTargetFilter

        /// <summary>
        /// Returns card ids of face-down monsters and face-down spell/trap or field-zone cards.
        /// </summary>
        /// <returns>
        /// A <see cref="T:YugiohBot.CardEffects.FieldTargetFilter"/> listing face-down field targets.
        /// The effect-source <see cref="T:YugiohBot.Board.CardId"/> argument is ignored.
        /// </returns>
        /// <remarks>Delegates to internal filter implementation.</remarks>
        /// <seealso cref="T:YugiohBot.CardEffects.FieldTargetFilter"/>
        /// <seealso cref="P:YugiohBot.CardEffects.Filters.Field.faceUp"/>
        val faceDown: FieldTargetFilter

        /// <summary>Returns card ids of trap cards on the field (any zone).</summary>
        /// <returns>
        /// A <see cref="T:YugiohBot.CardEffects.FieldTargetFilter"/> listing trap targets.
        /// The effect-source <see cref="T:YugiohBot.Board.CardId"/> argument is ignored.
        /// </returns>
        /// <remarks>Delegates to internal filter implementation.</remarks>
        /// <seealso cref="T:YugiohBot.CardEffects.FieldTargetFilter"/>
        /// <seealso cref="T:YugiohBot.Board.CardInfo"/>
        val isTrap: FieldTargetFilter

        /// <summary>
        /// Returns card ids in either player's spell/trap zones (excludes the Field Zone).
        /// </summary>
        /// <returns>
        /// A <see cref="T:YugiohBot.CardEffects.FieldTargetFilter"/> listing spell/trap-zone targets.
        /// The effect-source <see cref="T:YugiohBot.Board.CardId"/> argument is ignored.
        /// </returns>
        /// <remarks>Delegates to internal filter implementation.</remarks>
        /// <seealso cref="T:YugiohBot.CardEffects.FieldTargetFilter"/>
        val inSpellTrapZone: FieldTargetFilter

        /// <summary>
        /// Returns card ids of monsters in the <see cref="P:YugiohBot.Board.Board.BoardState.PlayerTurn"/>'s monster zones.
        /// </summary>
        /// <returns>
        /// A <see cref="T:YugiohBot.CardEffects.FieldTargetFilter"/> listing the turn player's monster-zone targets.
        /// The effect-source <see cref="T:YugiohBot.Board.CardId"/> argument is ignored.
        /// </returns>
        /// <remarks>Delegates to internal filter implementation.</remarks>
        /// <seealso cref="T:YugiohBot.CardEffects.FieldTargetFilter"/>
        /// <seealso cref="P:YugiohBot.CardEffects.Filters.controlledByActivePlayer"/>
        val controlledByActivePlayer: FieldTargetFilter

        /// <summary>
        /// Returns the intersection of card ids selected by every filter in the list.
        /// </summary>
        /// <param name="filters">Candidate field-target filters to combine.</param>
        /// <returns>A <see cref="T:YugiohBot.CardEffects.FieldTargetFilter"/> listing the intersection of matches.</returns>
        /// <remarks>Delegates to internal filter implementation. An empty list matches all field cards.</remarks>
        /// <seealso cref="M:YugiohBot.CardEffects.Filters.Field.anyOf(Microsoft.FSharp.Collections.FSharpList{YugiohBot.CardEffects.FieldTargetFilter})"/>
        val allOf: FieldTargetFilter list -> FieldTargetFilter

        /// <summary>
        /// Returns the union of card ids selected by any filter in the list.
        /// </summary>
        /// <param name="filters">Candidate field-target filters to combine.</param>
        /// <returns>A <see cref="T:YugiohBot.CardEffects.FieldTargetFilter"/> listing the union of matches.</returns>
        /// <remarks>Delegates to internal filter implementation.</remarks>
        /// <seealso cref="M:YugiohBot.CardEffects.Filters.Field.allOf(Microsoft.FSharp.Collections.FSharpList{YugiohBot.CardEffects.FieldTargetFilter})"/>
        val anyOf: FieldTargetFilter list -> FieldTargetFilter

        /// <summary>
        /// Returns the card ids selected by <paramref name="filter"/> that <paramref name="excluded"/> does not select.
        /// </summary>
        /// <param name="excluded">Field-target filter of card ids to leave out.</param>
        /// <param name="filter">Field-target filter of candidate card ids.</param>
        /// <returns>A <see cref="T:YugiohBot.CardEffects.FieldTargetFilter"/> listing the difference, in <paramref name="filter"/> order.</returns>
        /// <remarks>Delegates to internal filter implementation.</remarks>
        /// <seealso cref="M:YugiohBot.CardEffects.Filters.Field.allOf(Microsoft.FSharp.Collections.FSharpList{YugiohBot.CardEffects.FieldTargetFilter})"/>
        val excluding: excluded: FieldTargetFilter -> filter: FieldTargetFilter -> FieldTargetFilter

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
    /// Returns field monsters that have no equip matching <paramref name="equipFilter"/>.
    /// </summary>
    /// <param name="equipFilter">Equip attachment predicate that must match none of the monster's equips.</param>
    /// <returns>A <see cref="T:YugiohBot.CardEffects.Filter"/> listing monsters without a matching equip.</returns>
    /// <remarks>
    /// Delegates to internal filter implementation. The complement of
    /// <see cref="M:YugiohBot.CardEffects.Filters.hasEquip(YugiohBot.CardEffects.EquipFilter)"/> over all field monsters;
    /// a monster with no equips at all always matches.
    /// </remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.EquipFilter"/>
    /// <seealso cref="T:YugiohBot.CardEffects.Filter"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Filters.hasEquip(YugiohBot.CardEffects.EquipFilter)"/>
    val hasNoEquip: EquipFilter -> Filter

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
    /// <seealso cref="T:YugiohBot.Board.Board.FieldSpellTrap"/>
    val turnsSinceActivatedAtLeast: int -> EquipFilter

    /// <summary>Equip-filter combinators (intersection/union by card id).</summary>
    module Equip =
        /// <summary>
        /// Returns the intersection of equips selected by every filter in the list, keyed by <see cref="T:YugiohBot.Board.CardId"/>.
        /// </summary>
        /// <param name="filters">Candidate equip filters to combine.</param>
        /// <returns>An <see cref="T:YugiohBot.CardEffects.EquipFilter"/> listing the intersection of matches.</returns>
        /// <remarks>Delegates to internal filter implementation. An empty list matches all field spell/traps.</remarks>
        /// <seealso cref="M:YugiohBot.CardEffects.Filters.Equip.anyOf(Microsoft.FSharp.Collections.FSharpList{YugiohBot.CardEffects.EquipFilter})"/>
        val allOf: EquipFilter list -> EquipFilter

        /// <summary>
        /// Returns the union of equips selected by any filter in the list, keyed by <see cref="T:YugiohBot.Board.CardId"/>.
        /// </summary>
        /// <param name="filters">Candidate equip filters to combine.</param>
        /// <returns>An <see cref="T:YugiohBot.CardEffects.EquipFilter"/> listing the union of matches.</returns>
        /// <remarks>Delegates to internal filter implementation.</remarks>
        /// <seealso cref="M:YugiohBot.CardEffects.Filters.Equip.allOf(Microsoft.FSharp.Collections.FSharpList{YugiohBot.CardEffects.EquipFilter})"/>
        val anyOf: EquipFilter list -> EquipFilter
