namespace YugiohBot.CardEffects

open YugiohBot.Duel

/// <summary>Reusable position-change and targeting effect resolvers for <see cref="T:YugiohBot.CardEffects.MonsterDraft"/>.</summary>
module Effect =
    /// <summary>
    /// Prompts to return one opponent monster to the hand.
    /// Use with <see cref="M:YugiohBot.CardEffects.MonsterDraft.onChangeToAttack(Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Duel.GameState,Microsoft.FSharp.Core.FSharpResult{YugiohBot.Duel.ActionResolution,YugiohBot.Duel.GameError}},YugiohBot.CardEffects.MonsterDraft)"/>.
    /// </summary>
    /// <param name="state">Current duel state when the position change resolves.</param>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// </returns>
    /// <remarks>Delegates to internal clown effect implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    val ReturnOpponentToHand: (GameState -> Result<ActionResolution, GameError>)

    /// <summary>
    /// Prompts to destroy one opponent monster.
    /// Use with <see cref="M:YugiohBot.CardEffects.MonsterDraft.onChangeToDefense(Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Duel.GameState,Microsoft.FSharp.Core.FSharpResult{YugiohBot.Duel.ActionResolution,YugiohBot.Duel.GameError}},YugiohBot.CardEffects.MonsterDraft)"/>.
    /// </summary>
    /// <param name="state">Current duel state when the position change resolves.</param>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// </returns>
    /// <remarks>Delegates to internal clown effect implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    val DestroyOpponentMonster: (GameState -> Result<ActionResolution, GameError>)
