namespace YugiohBot.CardEffects

open YugiohBot.Duel

/// <summary>Fluent builder state for a monster card assembled from behaviour layers.</summary>
/// <remarks>Created via <see cref="M:YugiohBot.CardEffects.MonsterDraft.monster(System.String,System.Int32,System.Int32,System.Int32,YugiohBot.Duel.MonsterType,YugiohBot.Duel.Attribute)"/> and materialized with <see cref="M:YugiohBot.CardEffects.MonsterDraft.build(YugiohBot.CardEffects.MonsterDraft)"/>.</remarks>
[<NoEquality; NoComparison>]
type MonsterDraft = {
    /// <summary>Printed card name.</summary>
    name: string
    /// <summary>Monster level.</summary>
    level: int
    /// <summary>Printed attack points.</summary>
    atk: int
    /// <summary>Printed defense points.</summary>
    def: int
    /// <summary>Printed monster type.</summary>
    /// <seealso cref="T:YugiohBot.Duel.MonsterType"/>
    monsterType: MonsterType
    /// <summary>Printed attribute.</summary>
    /// <seealso cref="T:YugiohBot.Duel.Attribute"/>
    attribute: Attribute
    /// <summary>Ordered behaviour layers applied after the base card is created.</summary>
    /// <seealso cref="T:YugiohBot.Duel.Card"/>
    applyBehaviours: (Card -> Card) list
}

module MonsterDraft =
    /// <summary>Starts a monster draft with the given printed stats.</summary>
    /// <param name="name">Printed card name.</param>
    /// <param name="level">Monster level.</param>
    /// <param name="atk">Printed attack points.</param>
    /// <param name="def">Printed defense points.</param>
    /// <param name="monsterType">Printed monster type.</param>
    /// <param name="attribute">Printed attribute.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.MonsterDraft"/> with no behaviour layers.</returns>
    /// <remarks>Delegates to internal monster draft implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.MonsterType"/>
    /// <seealso cref="T:YugiohBot.Duel.Attribute"/>
    /// <seealso cref="M:YugiohBot.CardEffects.MonsterDraft.build(YugiohBot.CardEffects.MonsterDraft)"/>
    val monster:
        string -> int -> int -> int -> MonsterType -> Attribute -> MonsterDraft

    /// <summary>Appends a continuous stat buff behaviour layer to a monster draft.</summary>
    /// <param name="eligible">Predicate selecting monsters that receive the buff.</param>
    /// <param name="buff">Stat modification to apply.</param>
    /// <param name="draft">Monster draft to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.MonsterDraft"/> with the buff layer appended.</returns>
    /// <remarks>Delegates to internal monster draft implementation. Multiple calls accumulate rules.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.Eligible"/>
    /// <seealso cref="T:YugiohBot.CardEffects.Buff"/>
    val buff: Eligible -> Buff -> MonsterDraft -> MonsterDraft

    /// <summary>Appends a flip-effect behaviour layer that resolves when the monster is flipped face-up.</summary>
    /// <param name="resolveFlip">Resolution function invoked on battle or manual flip.</param>
    /// <param name="draft">Monster draft to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.MonsterDraft"/> with the flip layer appended.</returns>
    /// <remarks>Delegates to internal monster draft implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    val onFlip: (GameState -> Result<ActionResolution, GameError>) -> MonsterDraft -> MonsterDraft

    /// <summary>Appends a flip effect that reveals and reorders the top deck cards.</summary>
    /// <param name="lookCount">Maximum number of top deck cards to reveal.</param>
    /// <param name="draft">Monster draft to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.MonsterDraft"/> with the look-and-reorder flip layer appended.</returns>
    /// <remarks>Delegates to <see cref="M:YugiohBot.CardEffects.MonsterDraft.onFlip(Microsoft.FSharp.Core.FSharpFunc{YugiohBot.Duel.GameState,Microsoft.FSharp.Core.FSharpResult{YugiohBot.Duel.ActionResolution,YugiohBot.Duel.GameError}},YugiohBot.CardEffects.MonsterDraft)"/> with internal look-reorder resolution.</remarks>
    val onFlipLookReorder: int -> MonsterDraft -> MonsterDraft

    /// <summary>Appends a behaviour layer triggered when the monster changes to face-up Attack Position.</summary>
    /// <param name="resolveChangeToAttack">Resolution function invoked after a flip summon or defense-to-attack position change.</param>
    /// <param name="draft">Monster draft to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.MonsterDraft"/> with the attack-position layer appended.</returns>
    /// <remarks>Delegates to internal monster draft implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    val onChangeToAttack:
        (GameState -> Result<ActionResolution, GameError>) -> MonsterDraft -> MonsterDraft

    /// <summary>Appends a behaviour layer triggered when the monster changes to face-up Defense Position.</summary>
    /// <param name="resolveChangeToDefense">Resolution function invoked after an attack-to-defense position change.</param>
    /// <param name="draft">Monster draft to extend.</param>
    /// <returns>A new <see cref="T:YugiohBot.CardEffects.MonsterDraft"/> with the defense-position layer appended.</returns>
    /// <remarks>Delegates to internal monster draft implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    val onChangeToDefense:
        (GameState -> Result<ActionResolution, GameError>) -> MonsterDraft -> MonsterDraft

    /// <summary>Materializes a monster draft into a playable <see cref="T:YugiohBot.Duel.Card"/>.</summary>
    /// <param name="draft">Completed monster draft.</param>
    /// <returns>A <see cref="T:YugiohBot.Duel.Card"/> with base hooks and all appended behaviour layers.</returns>
    /// <remarks>Delegates to internal monster draft implementation.</remarks>
    /// <seealso cref="T:YugiohBot.CardEffects.MonsterDraft"/>
    /// <seealso cref="T:YugiohBot.Duel.Card"/>
    val build: MonsterDraft -> Card
