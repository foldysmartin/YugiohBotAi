namespace YugiohBot.Cards

open YugiohBot.Board

open YugiohBot.Duel
module Cards =
    /// <summary>Returns all built-in card definitions available for deck construction.</summary>
    /// <returns>Catalog of <see cref="T:YugiohBot.Cards.CardDefinition"/> values.</returns>
    /// <remarks>Delegates to internal card data catalog.</remarks>
    /// <seealso cref="M:YugiohBot.Cards.Cards.instantiate(YugiohBot.Cards.CardDefinition)"/>
    val all: CardDefinition list

    /// <summary>Creates a playable card instance from a static definition.</summary>
    /// <param name="definition">Template to instantiate.</param>
    /// <returns>A <see cref="T:YugiohBot.Duel.Card"/> with effect behavior wired for the definition key.</returns>
    /// <remarks>Delegates to internal deck logic.</remarks>
    /// <seealso cref="T:YugiohBot.Cards.CardDefinition"/>
    /// <seealso cref="T:YugiohBot.Duel.Card"/>
    val instantiate: CardDefinition -> Card

    /// <summary>Validates and instantiates a fixed deck list.</summary>
    /// <param name="definitions">Ordered deck list of card templates.</param>
    /// <returns>
    /// <c>Ok</c> with instantiated <see cref="T:YugiohBot.Duel.Card"/> list,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Cards.DeckError"/>.
    /// </returns>
    /// <remarks>Delegates to internal deck logic.</remarks>
    /// <seealso cref="M:YugiohBot.Cards.Cards.buildRandom(System.Random,System.Collections.Generic.IReadOnlyList{YugiohBot.Cards.CardDefinition})"/>
    val build: CardDefinition list -> Result<Card list, DeckError>

    /// <summary>Builds a random legal deck from a card pool.</summary>
    /// <param name="rng">Random source for shuffling.</param>
    /// <param name="pool">Candidate card templates.</param>
    /// <returns>
    /// <c>Ok</c> with a shuffled 40-card <see cref="T:YugiohBot.Duel.Card"/> list,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Cards.DeckError"/>.
    /// </returns>
    /// <remarks>Delegates to internal deck logic.</remarks>
    /// <seealso cref="M:YugiohBot.Cards.Cards.build(Microsoft.FSharp.Collections.FSharpList{YugiohBot.Cards.CardDefinition})"/>
    val buildRandom: System.Random -> CardDefinition list -> Result<Card list, DeckError>
