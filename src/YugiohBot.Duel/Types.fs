namespace YugiohBot.Duel

// Public types (§3) — defined here; consumed via the YugiohBot.Duel namespace and Duel.fs facade.

type PlayerId =
    | Player1
    | Player2

type Phase =
    | DrawPhase
    | StandbyPhase
    | MainPhase

type GameAction =
    | Draw
    | EndPhase

type CardAction =
    | NoOp

type CardId = System.Guid

type CardInfo =
    | Monster of name: string * attack: int * defense: int * level: int

[<NoEquality; NoComparison>]
type Card = {
    id: CardId
    apply: GameState -> CardAction -> Result<GameState, GameError>
    actions: GameState -> CardAction list
    info: CardInfo
}

and [<NoEquality; NoComparison>] PlayerZones = {
    Deck: Card list
    Hand: Card list
}

and [<NoEquality; NoComparison>] GameState = {
    ActivePlayer: PlayerId
    TurnNumber: int
    Phase: Phase
    Zones: Map<PlayerId, PlayerZones>
    GameOver: (PlayerId * GameEndReason) option
}

and GameEndReason =
    | DeckOut of Loser: PlayerId

and GameError =
    | GameIsOver
    | ActionNotAvailable of GameAction

and SetupError =
    | DeckTooSmall of PlayerId * required: int * actual: int
