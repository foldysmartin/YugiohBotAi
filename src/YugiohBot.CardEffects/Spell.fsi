namespace YugiohBot.CardEffects

open YugiohBot.Board

open YugiohBot.Duel
/// <summary>Typed spell construction API grouped by spell kind.</summary>
/// <remarks>
/// Each kind has its own fluent draft type to ensure only legal behaviour layers can be applied.
/// Use <see cref="M:YugiohBot.CardEffects.Spell.Normal.build(YugiohBot.CardEffects.Spell.Normal.T)"/>,
/// <see cref="M:YugiohBot.CardEffects.Spell.Field.build(YugiohBot.CardEffects.Spell.Field.T)"/>,
/// or <see cref="M:YugiohBot.CardEffects.Spell.Equip.build(YugiohBot.CardEffects.Spell.Equip.T)"/> to materialize a playable <see cref="T:YugiohBot.Duel.Card"/>.
/// </remarks>
module Spell =

    /// <summary>Normal spell fluent draft API.</summary>
    module Normal =

        /// <summary>Fluent builder state for a normal spell.</summary>
        [<NoEquality; NoComparison>]
        type T

        /// <summary>Starts a normal spell draft with the given card name.</summary>
        /// <param name="name">Printed card name.</param>
        /// <returns>A new normal spell draft with no behaviour layers.</returns>
        /// <remarks>Delegates to internal spell builder implementation.</remarks>
        val create: name: string -> T

        /// <summary>Appends a life-gain behaviour layer that heals the active player on activation.</summary>
        /// <param name="amount">Life points to gain.</param>
        /// <param name="draft">Normal spell draft to extend.</param>
        /// <returns>A new draft with the life-gain layer appended.</returns>
        /// <remarks>Delegates to internal spell builder implementation.</remarks>
        /// <seealso cref="M:YugiohBot.CardEffects.Spell.Normal.build(YugiohBot.CardEffects.Spell.Normal.T)"/>
        val withLifeGainActivePlayer: amount: int -> draft: T -> T

        /// <summary>Appends a life-gain behaviour layer that prompts for a player target on activation.</summary>
        /// <param name="amount">Life points to gain for the selected player.</param>
        /// <param name="draft">Normal spell draft to extend.</param>
        /// <returns>A new draft with the life-gain layer appended.</returns>
        /// <remarks>Delegates to internal spell builder implementation.</remarks>
        /// <seealso cref="T:YugiohBot.Duel.Action"/>
        /// <seealso cref="M:YugiohBot.CardEffects.Spell.Normal.build(YugiohBot.CardEffects.Spell.Normal.T)"/>
        val withLifeGainSelectedPlayer: amount: int -> draft: T -> T

        /// <summary>Appends a swap-attack-and-defense behaviour layer for face-up field monsters.</summary>
        /// <param name="draft">Normal spell draft to extend.</param>
        /// <returns>A new draft with the swap layer appended.</returns>
        /// <remarks>
        /// Delegates to internal spell builder implementation. Modifications are removed at turn end.
        /// The engine invokes continuous effects only for face-up field cards.
        /// Continuous effects must return <see cref="T:YugiohBot.Duel.ActionResolution"/> cases in the <c>Resolvable</c> form only; any <c>AwaitingInput</c> result is ignored by the engine.
        /// </remarks>
        /// <seealso cref="T:YugiohBot.Board.Modification"/>
        /// <seealso cref="M:YugiohBot.CardEffects.Spell.Normal.build(YugiohBot.CardEffects.Spell.Normal.T)"/>
        val withSwapAttackDefense: draft: T -> T

        /// <summary>Materializes a normal spell draft into a playable <see cref="T:YugiohBot.Duel.Card"/>.</summary>
        /// <param name="draft">Completed normal spell draft.</param>
        /// <returns>A <see cref="T:YugiohBot.Duel.Card"/> with base hooks and all appended behaviour layers.</returns>
        /// <remarks>Delegates to internal spell builder implementation.</remarks>
        /// <seealso cref="T:YugiohBot.Duel.Card"/>
        val build: draft: T -> Card

    /// <summary>Field spell fluent draft API.</summary>
    module Field =

        /// <summary>Fluent builder state for a field spell.</summary>
        [<NoEquality; NoComparison>]
        type T

        /// <summary>Starts a field spell draft with the given card name.</summary>
        /// <param name="name">Printed card name.</param>
        /// <returns>A new field spell draft with no behaviour layers.</returns>
        /// <remarks>Delegates to internal spell builder implementation.</remarks>
        val create: name: string -> T

        /// <summary>Appends a stat buff behaviour layer to a field spell draft.</summary>
        /// <param name="filter">Filter selecting monsters that receive the buff.</param>
        /// <param name="buff">Stat modification to apply.</param>
        /// <param name="draft">Field spell draft to extend.</param>
        /// <returns>A new draft with the buff layer appended.</returns>
        /// <remarks>Delegates to internal spell builder implementation. Multiple calls accumulate rules.</remarks>
        /// <seealso cref="T:YugiohBot.CardEffects.Filter"/>
        /// <seealso cref="T:YugiohBot.CardEffects.Buff"/>
        /// <seealso cref="M:YugiohBot.CardEffects.Spell.Field.build(YugiohBot.CardEffects.Spell.Field.T)"/>
        val withBuff: filter: Filter -> buff: Buff -> draft: T -> T

        /// <summary>Materializes a field spell draft into a playable <see cref="T:YugiohBot.Duel.Card"/>.</summary>
        /// <param name="draft">Completed field spell draft.</param>
        /// <returns>A <see cref="T:YugiohBot.Duel.Card"/> with base hooks and all appended behaviour layers.</returns>
        /// <remarks>Delegates to internal spell builder implementation.</remarks>
        /// <seealso cref="T:YugiohBot.Duel.Card"/>
        val build: draft: T -> Card

    /// <summary>Equip spell fluent draft API.</summary>
    module Equip =

        /// <summary>Fluent builder state for an equip spell.</summary>
        [<NoEquality; NoComparison>]
        type T

        /// <summary>Starts an equip spell draft with the given card name.</summary>
        /// <param name="name">Printed card name.</param>
        /// <returns>A new equip spell draft with no behaviour layers.</returns>
        /// <remarks>Delegates to internal spell builder implementation.</remarks>
        val create: name: string -> T

        /// <summary>Appends a stat buff behaviour layer to an equip spell draft.</summary>
        /// <param name="filter">Filter selecting monsters that receive the buff.</param>
        /// <param name="buff">Stat modification to apply.</param>
        /// <param name="draft">Equip spell draft to extend.</param>
        /// <returns>A new draft with the buff layer appended.</returns>
        /// <remarks>Delegates to internal spell builder implementation. Multiple calls accumulate rules.</remarks>
        /// <seealso cref="T:YugiohBot.CardEffects.Filter"/>
        /// <seealso cref="T:YugiohBot.CardEffects.Buff"/>
        /// <seealso cref="M:YugiohBot.CardEffects.Spell.Equip.build(YugiohBot.CardEffects.Spell.Equip.T)"/>
        val withBuff: filter: Filter -> buff: Buff -> draft: T -> T

        /// <summary>Materializes an equip spell draft into a playable <see cref="T:YugiohBot.Duel.Card"/>.</summary>
        /// <param name="draft">Completed equip spell draft.</param>
        /// <returns>A <see cref="T:YugiohBot.Duel.Card"/> with base hooks and all appended behaviour layers.</returns>
        /// <remarks>Delegates to internal spell builder implementation.</remarks>
        /// <seealso cref="T:YugiohBot.Duel.Card"/>
        val build: draft: T -> Card

