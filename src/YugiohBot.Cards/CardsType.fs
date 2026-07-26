namespace YugiohBot.Cards

open YugiohBot.Board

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
    | Trap of {| Key: string; Name: string; TrapType: TrapType |}

type DeckError =
    | WrongSize of expected: int * actual: int
    | TooManyCopies of definitionKey: string * count: int
    | EmptyCardPool

module CardDefinition =
    let key = function
        | Monster monster -> monster.Key
        | Spell spell -> spell.Key
        | Trap trap -> trap.Key

    let name = function
        | Monster monster -> monster.Name
        | Spell spell -> spell.Name
        | Trap trap -> trap.Name
