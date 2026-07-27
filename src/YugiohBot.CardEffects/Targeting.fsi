namespace YugiohBot.CardEffects

open YugiohBot.Board

open YugiohBot.Duel
/// <summary>Composable field-target matching factories for card effect resolution.</summary>
module Targeting =
    /// <summary>
    /// Prompts to select one card matching <paramref name="selectFilter"/>, then destroys it if still legal.
    /// </summary>
    /// <param name="destroyFilter">
    /// When <c>None</c>, emits <c>Destroyed</c> only if the target still matches <paramref name="selectFilter"/>
    /// (never <c>Revealed</c>/<c>Unrevealed</c>).
    /// When <c>Some</c>, applies the reveal/destroy matrix: face-down pass →
    /// <c>Revealed</c>+<c>Destroyed</c>; face-down fail → <c>Revealed</c>+<c>Unrevealed</c>;
    /// face-up pass → <c>Destroyed</c>; face-up fail → none.
    /// </param>
    /// <param name="selectFilter">Legal targets offered for selection; receives <paramref name="sourceCardId"/>.</param>
    /// <param name="sourceCardId">Effect source used by filters such as <see cref="P:YugiohBot.CardEffects.Filters.self"/>.</param>
    /// <param name="state">Current duel state when the effect resolves.</param>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.DuelError"/>.
    /// Empty <paramref name="selectFilter"/> yields <c>Resolvable</c> with no events (no chain link).
    /// </returns>
    /// <remarks>Delegates to internal target selection implementation.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.FieldTargetFilter"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.DuelError"/>
    /// <seealso cref="P:YugiohBot.CardEffects.Filters.opponentMonster"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.returnOneMatching(YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Board.CardId,YugiohBot.Board.Board.BoardState)"/>
    val destroyOneMatching:
        FieldTargetFilter option
            -> FieldTargetFilter
            -> CardId
            -> Board.BoardState
            -> Result<ActionResolution, DuelError>

    /// <summary>
    /// Prompts to select one card matching <paramref name="selectFilter"/>, then returns it to hand if still legal.
    /// </summary>
    /// <param name="selectFilter">Legal targets offered for selection; receives <paramref name="sourceCardId"/>.</param>
    /// <param name="sourceCardId">Effect source used by filters such as <see cref="P:YugiohBot.CardEffects.Filters.self"/>.</param>
    /// <param name="state">Current duel state when the effect resolves.</param>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.DuelError"/>.
    /// Empty <paramref name="selectFilter"/> yields <c>Resolvable</c> with no events (no chain link).
    /// </returns>
    /// <remarks>Delegates to internal target selection implementation.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.FieldTargetFilter"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.DuelError"/>
    /// <seealso cref="P:YugiohBot.CardEffects.Filters.opponentMonster"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.destroyOneMatching(Microsoft.FSharp.Core.FSharpOption{YugiohBot.CardEffects.FieldTargetFilter},YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Board.CardId,YugiohBot.Board.Board.BoardState)"/>
    val returnOneMatching:
        FieldTargetFilter -> CardId -> Board.BoardState -> Result<ActionResolution, DuelError>

    /// <summary>
    /// Returns every card currently matching <paramref name="selectFilter"/> to hand (no selection input).
    /// </summary>
    /// <param name="selectFilter">Filter of field targets to return; receives <paramref name="sourceCardId"/>.</param>
    /// <param name="sourceCardId">Effect source used by filters such as <see cref="P:YugiohBot.CardEffects.Filters.self"/>.</param>
    /// <param name="state">Current duel state when the effect resolves.</param>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/> emitting
    /// <c>ReturnedToHand</c> for each current match, or none when the filter is empty.
    /// </returns>
    /// <remarks>
    /// Delegates to internal target selection implementation.
    /// Bind <paramref name="sourceCardId"/> via
    /// <see cref="M:YugiohBot.CardEffects.Monster.withTrigger(YugiohBot.CardEffects.Monster.TriggerWhen,Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Board.CardId,Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Board.Board.BoardState,Microsoft.FSharp.Core.FSharpResult{YugiohBot.Duel.ActionResolution,YugiohBot.Duel.DuelError}}},YugiohBot.CardEffects.Monster.T)"/>.
    /// </remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.FieldTargetFilter"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.DuelError"/>
    /// <seealso cref="P:YugiohBot.CardEffects.Filters.self"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.returnOneMatching(YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Board.CardId,YugiohBot.Board.Board.BoardState)"/>
    val returnAllMatching:
        FieldTargetFilter -> CardId -> Board.BoardState -> Result<ActionResolution, DuelError>

    /// <summary>
    /// Looks at up to <paramref name="lookCount"/> cards from the top of the source card's controller's deck,
    /// then prompts that player to reorder them via <c>PlacedOnDeckTop</c>.
    /// </summary>
    /// <param name="lookCount">Maximum number of top deck cards to look at.</param>
    /// <param name="sourceCardId">Effect source used to determine the controller whose deck is looked at.</param>
    /// <param name="state">Current duel state when the effect resolves.</param>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/> emitting <c>LookedAtDeck</c>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.DuelError"/>.
    /// Empty deck yields <c>Resolvable</c> with no events.
    /// </returns>
    /// <remarks>
    /// Delegates to internal look-reorder implementation.
    /// Bind via <see cref="M:YugiohBot.CardEffects.Monster.withFlip(Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Board.CardId,Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Board.Board.BoardState,Microsoft.FSharp.Core.FSharpResult{YugiohBot.Duel.ActionResolution,YugiohBot.Duel.DuelError}}},YugiohBot.CardEffects.Monster.T)"/>;
    /// the flip layer opens reorder input when this source emits <c>LookedAtDeck</c>.
    /// </remarks>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.DuelError"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Monster.withFlip(Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Board.CardId,Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Board.Board.BoardState,Microsoft.FSharp.Core.FSharpResult{YugiohBot.Duel.ActionResolution,YugiohBot.Duel.DuelError}}},YugiohBot.CardEffects.Monster.T)"/>
    val lookReorder:
        int -> CardId -> Board.BoardState -> Result<ActionResolution, DuelError>

    /// <summary>
    /// Draws <paramref name="count"/> cards for the controller of <paramref name="sourceCardId"/>
    /// when that card is on the field or in the graveyard.
    /// </summary>
    /// <param name="count">Number of cards to draw.</param>
    /// <param name="sourceCardId">Effect source whose controller receives the draw.</param>
    /// <param name="state">Current duel state when the effect resolves.</param>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/> emitting
    /// <c>Drawn</c> for the controller, or <c>Resolvable</c> with no events if the source is neither
    /// on the field nor in the graveyard.
    /// Empty deck at draw time sets <c>GameOver</c> via <c>DeckOut</c> when events apply.
    /// </returns>
    /// <remarks>Delegates to internal target selection implementation. Bind <paramref name="sourceCardId"/> via <see cref="M:YugiohBot.CardEffects.Monster.withFlip(Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Board.CardId,Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Board.Board.BoardState,Microsoft.FSharp.Core.FSharpResult{YugiohBot.Duel.ActionResolution,YugiohBot.Duel.DuelError}}},YugiohBot.CardEffects.Monster.T)"/>.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.DuelError"/>
    /// <seealso cref="F:YugiohBot.Board.Event.Drawn"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Monster.withFlip(Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Board.CardId,Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Board.Board.BoardState,Microsoft.FSharp.Core.FSharpResult{YugiohBot.Duel.ActionResolution,YugiohBot.Duel.DuelError}}},YugiohBot.CardEffects.Monster.T)"/>
    val drawForController:
        int -> CardId -> Board.BoardState -> Result<ActionResolution, DuelError>
