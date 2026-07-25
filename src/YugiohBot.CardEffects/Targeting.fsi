namespace YugiohBot.CardEffects

open YugiohBot.Duel

/// <summary>Composable field-target matching factories for card effect resolution.</summary>
module Targeting =
    /// <summary>
    /// Prompts to select one card matching <paramref name="selectFilter"/>, then destroys it if still legal.
    /// </summary>
    /// <param name="destroyFilter">
    /// When <c>None</c>, emits <c>Destroyed</c> only if the target still matches <paramref name="selectFilter"/>
    /// (never <c>Revealed</c>/<c>Unrevealed</c>).
    /// When <c>Some</c>, emits <c>Destroyed</c> only if the target still matches both filters.
    /// </param>
    /// <param name="selectFilter">Legal targets offered for selection.</param>
    /// <param name="state">Current duel state when the effect resolves.</param>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// Empty <paramref name="selectFilter"/> yields <c>Resolvable</c> with no events (no chain link).
    /// </returns>
    /// <remarks>Delegates to internal target selection implementation.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.FieldTargetFilter"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    /// <seealso cref="P:YugiohBot.CardEffects.Filters.opponentMonster"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.returnOneMatching(YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Duel.GameState)"/>
    val destroyOneMatching:
        FieldTargetFilter option
            -> FieldTargetFilter
            -> GameState
            -> Result<ActionResolution, GameError>

    /// <summary>
    /// Prompts to select one card matching <paramref name="selectFilter"/>, then returns it to hand if still legal.
    /// </summary>
    /// <param name="selectFilter">Legal targets offered for selection.</param>
    /// <param name="state">Current duel state when the effect resolves.</param>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// Empty <paramref name="selectFilter"/> yields <c>Resolvable</c> with no events (no chain link).
    /// </returns>
    /// <remarks>Delegates to internal target selection implementation.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.FieldTargetFilter"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    /// <seealso cref="P:YugiohBot.CardEffects.Filters.opponentMonster"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.destroyOneMatching(Microsoft.FSharp.Core.FSharpOption{YugiohBot.CardEffects.FieldTargetFilter},YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Duel.GameState)"/>
    val returnOneMatching:
        FieldTargetFilter -> GameState -> Result<ActionResolution, GameError>
