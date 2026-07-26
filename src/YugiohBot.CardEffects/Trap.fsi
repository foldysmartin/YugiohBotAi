namespace YugiohBot.CardEffects

open YugiohBot.Board

open YugiohBot.Duel
/// <summary>Typed trap construction API grouped by trap kind.</summary>
/// <remarks>
/// Use <see cref="M:YugiohBot.CardEffects.Trap.Normal.build(YugiohBot.CardEffects.Trap.Normal.T)"/> to materialize a playable <see cref="T:YugiohBot.Duel.Card"/>.
/// </remarks>
module Trap =

    /// <summary>Normal trap fluent draft API.</summary>
    module Normal =

        /// <summary>Fluent builder state for a normal trap.</summary>
        [<NoEquality; NoComparison>]
        type T

        /// <summary>Starts a normal trap draft with the given card name.</summary>
        /// <param name="name">Printed card name.</param>
        /// <returns>A new normal trap draft with no behaviour layers.</returns>
        /// <remarks>Delegates to internal trap builder implementation.</remarks>
        val create: name: string -> T

        /// <summary>
        /// Appends a burn behaviour that inflicts damage to the opponent for each monster they control.
        /// </summary>
        /// <param name="damagePerMonster">Life points lost per opponent monster at resolution.</param>
        /// <param name="draft">Normal trap draft to extend.</param>
        /// <returns>A new draft with the burn layer appended.</returns>
        /// <remarks>
        /// Delegates to internal trap builder implementation.
        /// Monster count is taken from the board at chain resolution; face-up and face-down monsters both count.
        /// Zero monsters yields no <see cref="T:YugiohBot.Duel.GameEvent"/> life-point loss; the trap is still destroyed.
        /// </remarks>
        /// <seealso cref="M:YugiohBot.CardEffects.Trap.Normal.build(YugiohBot.CardEffects.Trap.Normal.T)"/>
        val withDamagePerOpponentMonster: damagePerMonster: int -> draft: T -> T

        /// <summary>Materializes a normal trap draft into a playable <see cref="T:YugiohBot.Duel.Card"/>.</summary>
        /// <param name="draft">Completed normal trap draft.</param>
        /// <returns>A <see cref="T:YugiohBot.Duel.Card"/> with base hooks and all appended behaviour layers.</returns>
        /// <remarks>Delegates to internal trap builder implementation.</remarks>
        /// <seealso cref="T:YugiohBot.Duel.Card"/>
        val build: draft: T -> Card
