namespace YugiohBot.Duel

// Public types (§3) — defined here; consumed via the YugiohBot.Duel namespace and Duel.fs facade.

type PlayerId =
    | Player1
    | Player2

type Phase =
    | DrawPhase
    | StandbyPhase
    | MainPhase1
    | BattlePhase
    | MainPhase2
    | EndPhase

type Position =
    | FaceUpAttack
    | FaceUpDefense
    | FaceDownDefense

type CardAction =
    | NoOp

type CardId = System.Guid

type CardInfo =
    | Monster of name: string * attack: int * defense: int * level: int
    | Other of name: string

type AttackTarget =
    | Monster of defenderZoneIndex: int
    | Direct

type GameAction =
    | NormalSummon of handCardId: CardId * zoneIndex: int
    | SetMonster of handCardId: CardId * zoneIndex: int
    | FlipMonster of zoneIndex: int
    | ChangePosition of zoneIndex: int
    | EnterBattlePhase
    | EnterMainPhase2
    | EnterEndPhase
    | Attack of attackerZoneIndex: int * target: AttackTarget

[<NoEquality; NoComparison>]
type Card = {
    id: CardId
    apply: GameState -> CardAction -> Result<GameState, GameError>
    actions: GameState -> CardAction list
    info: CardInfo
}

and [<NoEquality; NoComparison>] FieldMonster = {
    Card: Card
    Position: Position
    SummonedOnTurn: int
    PositionChangedOnTurn: int option
    AttackedOnTurn: int option
}

and [<NoEquality; NoComparison>] PlayerZones = {
    Deck: Card list
    Hand: Card list
    MonsterZones: FieldMonster option list
    Graveyard: Card list
    NormalSummonOnTurn: int option
}

and [<NoEquality; NoComparison>] GameState = {
    ActivePlayer: PlayerId
    TurnNumber: int
    Phase: Phase
    Zones: Map<PlayerId, PlayerZones>
    LifePoints: Map<PlayerId, int>
    GameOver: (PlayerId * GameEndReason) option
}

and GameEndReason =
    | DeckOut of Loser: PlayerId
    | LifePointsDepleted of Loser: PlayerId

and GameError =
    | GameIsOver
    | ActionNotAvailable of GameAction
    | CardNotInHand of CardId
    | ZoneOccupied of zoneIndex: int
    | ZoneEmpty of zoneIndex: int
    | NotAMonster of CardId
    | NormalSummonAlreadyUsed
    | MonsterSummonedThisTurn of zoneIndex: int
    | PositionAlreadyChanged of zoneIndex: int
    | InvalidPositionForFlip of zoneIndex: int
    | InvalidPositionForChange of zoneIndex: int
    | BattlePhaseNotAllowedOnTurnOne
    | InvalidZoneIndex of zoneIndex: int
    | MonsterAlreadyAttacked of zoneIndex: int
    | AttackerNotInAttackPosition of zoneIndex: int
    | DirectAttackNotAllowed
    | DefenderZoneEmpty of zoneIndex: int
    | CannotAttackOwnMonster of zoneIndex: int

and SetupError =
    | DeckTooSmall of PlayerId * required: int * actual: int