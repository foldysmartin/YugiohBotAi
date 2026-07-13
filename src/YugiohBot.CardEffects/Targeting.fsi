namespace YugiohBot.CardEffects

open YugiohBot.Duel

/// <summary>Reusable opponent-monster target selection for card effect resolution.</summary>
module Targeting =
    /// <summary>
    /// Prompts the active player to select one opponent monster, then resolves with the chosen target.
    /// </summary>
    /// <param name="resolveTarget">Resolution applied after a valid opponent monster is selected.</param>
    /// <param name="state">Current duel state when the effect resolves.</param>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// </returns>
    /// <remarks>Delegates to internal target selection implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.returnOpponentToHand(YugiohBot.Duel.GameState)"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.destroyOpponentMonster(YugiohBot.Duel.GameState)"/>
    val selectOpponentMonster:
        (CardId -> ActionResolution) -> GameState -> Result<ActionResolution, GameError>

    /// <summary>
    /// Prompts to return one opponent monster to the hand.
    /// Use with <see cref="M:YugiohBot.CardEffects.Monster.withChangeToAttack(Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Duel.GameState,Microsoft.FSharp.Core.FSharpResult{YugiohBot.Duel.ActionResolution,YugiohBot.Duel.GameError}},YugiohBot.CardEffects.Monster.T)"/>.
    /// </summary>
    /// <param name="state">Current duel state when the position change resolves.</param>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// </returns>
    /// <remarks>Delegates to internal target selection implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.selectOpponentMonster(Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Duel.CardId,YugiohBot.Duel.ActionResolution},YugiohBot.Duel.GameState)"/>
    val returnOpponentToHand: GameState -> Result<ActionResolution, GameError>

    /// <summary>
    /// Prompts to destroy one opponent monster.
    /// Use with <see cref="M:YugiohBot.CardEffects.Monster.withChangeToDefense(Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Duel.GameState,Microsoft.FSharp.Core.FSharpResult{YugiohBot.Duel.ActionResolution,YugiohBot.Duel.GameError}},YugiohBot.CardEffects.Monster.T)"/>.
    /// </summary>
    /// <param name="state">Current duel state when the position change resolves.</param>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// </returns>
    /// <remarks>Delegates to internal target selection implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    /// <seealso cref="M:YugiohBot.CardEffects.Targeting.selectOpponentMonster(Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Duel.CardId,YugiohBot.Duel.ActionResolution},YugiohBot.Duel.GameState)"/>
    val destroyOpponentMonster: GameState -> Result<ActionResolution, GameError>
