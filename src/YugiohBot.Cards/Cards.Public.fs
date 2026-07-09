namespace YugiohBot.Cards

open YugiohBot.Duel

type CardDefinition =
    | Monster of
        {| Key: string
           Name: string
           Attack: int
           Defense: int
           Level: int
           MonsterType: MonsterType
           Attribute: Attribute |}
    | Spell of {| Key: string; Name: string; SpellType: SpellType |}

type DeckError =
    | WrongSize of expected: int * actual: int
    | TooManyCopies of definitionKey: string * count: int
    | EmptyCardPool

module CardDefinition =
    let key = function
        | Monster monster -> monster.Key
        | Spell spell -> spell.Key

    let name = function
        | Monster monster -> monster.Name
        | Spell spell -> spell.Name
