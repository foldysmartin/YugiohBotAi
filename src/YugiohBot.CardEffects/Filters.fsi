namespace YugiohBot.CardEffects

open YugiohBot.Duel

module Filters =
    /// <summary>Returns <c>true</c> when a field monster has the given monster type.</summary>
    /// <param name="monsterType">Expected <see cref="T:YugiohBot.Duel.MonsterType"/>.</param>
    /// <param name="fieldMonster">Monster to test.</param>
    /// <returns><c>true</c> when the monster's printed type matches.</returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.MonsterType"/>
    /// <seealso cref="T:YugiohBot.Duel.FieldMonster"/>
    val hasType: MonsterType -> FieldMonster -> bool

    /// <summary>Returns <c>true</c> when a field monster has the given attribute.</summary>
    /// <param name="attribute">Expected <see cref="T:YugiohBot.Duel.Attribute"/>.</param>
    /// <param name="fieldMonster">Monster to test.</param>
    /// <returns><c>true</c> when the monster's printed attribute matches.</returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.Attribute"/>
    /// <seealso cref="T:YugiohBot.Duel.FieldMonster"/>
    val hasAttribute: Attribute -> FieldMonster -> bool

    /// <summary>Returns <c>true</c> when any predicate in the list matches the field monster.</summary>
    /// <param name="predicates">Candidate filters to combine with logical OR.</param>
    /// <param name="fieldMonster">Monster to test.</param>
    /// <returns><c>true</c> when at least one predicate succeeds.</returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="M:YugiohBot.CardEffects.Filters.allOf(Microsoft.FSharp.Collections.FSharpList{System.Func{YugiohBot.Duel.FieldMonster,System.Boolean}},YugiohBot.Duel.FieldMonster)"/>
    val anyOf: (FieldMonster -> bool) list -> FieldMonster -> bool

    /// <summary>Returns <c>true</c> when every predicate in the list matches the field monster.</summary>
    /// <param name="predicates">Candidate filters to combine with logical AND.</param>
    /// <param name="fieldMonster">Monster to test.</param>
    /// <returns><c>true</c> when all predicates succeed.</returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="M:YugiohBot.CardEffects.Filters.anyOf(Microsoft.FSharp.Collections.FSharpList{System.Func{YugiohBot.Duel.FieldMonster,System.Boolean}},YugiohBot.Duel.FieldMonster)"/>
    val allOf: (FieldMonster -> bool) list -> FieldMonster -> bool

    /// <summary>Returns <c>true</c> when a field monster is face-up.</summary>
    /// <param name="fieldMonster">Monster to test.</param>
    /// <returns><c>true</c> for face-up attack or defense positions.</returns>
    /// <remarks>Delegates to internal filter implementation.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.Position"/>
    val faceUp: FieldMonster -> bool
