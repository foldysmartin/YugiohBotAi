namespace YugiohBot.Cards

open YugiohBot.Board

open YugiohBot.Duel
/// <summary>Static card template for deck construction.</summary>
type CardDefinition =
    /// <summary>Monster card definition with printed stats and traits.</summary>
    | Monster of
        {| Key: string
           Name: string
           Attack: int
           Defense: int
           Level: int
           MonsterType: MonsterType
           Attribute: Attribute |}
    /// <summary>Spell card definition with printed name and spell type.</summary>
    | Spell of {| Key: string; Name: string; SpellType: SpellType |}
    /// <summary>Trap card definition with printed name and trap type.</summary>
    | Trap of {| Key: string; Name: string; TrapType: TrapType |}

/// <summary>Deck validation failure reported when building a deck.</summary>
type DeckError =
    /// <summary>Deck does not contain the required number of cards.</summary>
    | WrongSize of expected: int * actual: int
    /// <summary>A card appears more than the allowed number of copies.</summary>
    | TooManyCopies of definitionKey: string * count: int
    /// <summary>Random deck build was requested with an empty card pool.</summary>
    | EmptyCardPool

/// <summary>Helpers for reading <see cref="T:YugiohBot.Cards.CardDefinition"/> values.</summary>
module CardDefinition =
    /// <summary>Returns the stable definition key used for copy limits and lookup.</summary>
    /// <param name="definition">Card template to inspect.</param>
    /// <returns>Unique key string for the definition.</returns>
    /// <seealso cref="T:YugiohBot.Cards.CardDefinition"/>
    val key: CardDefinition -> string

    /// <summary>Returns the printed card name for a definition.</summary>
    /// <param name="definition">Card template to inspect.</param>
    /// <returns>Printed name string.</returns>
    /// <seealso cref="T:YugiohBot.Cards.CardDefinition"/>
    val name: CardDefinition -> string
