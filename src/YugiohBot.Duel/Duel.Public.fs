namespace YugiohBot.Duel

type PlayerId =
    | Player1
    | Player2

type Position =
    | FaceUpAttack
    | FaceUpDefense
    | FaceDownDefense

type CardId = System.Guid

type CardInfo =
    | Monster of name: string * attack: int * defense: int * level: int
    | Other of name: string

type AttackTarget =
    | Monster of defenderCardId: CardId
    | Direct

type DamageTiming =
    | Start
    | BeforeDamageCalculation
    | DamageCalculation of flipped: CardId option
    | AfterDamageCalculation of flipped: CardId option * destroyed: CardId[]
    | End of destroyed: CardId[]

type AttackContext = {
    attackerId: CardId
    target: AttackTarget
}

type BattleStep =
    | Start
    | Battle
    | Damage of context: AttackContext * timing: DamageTiming
    | End

type Phase =
    | DrawPhase
    | StandbyPhase
    | MainPhase1
    | BattlePhase of BattleStep
    | MainPhase2
    | EndPhase

type GameAction =
    | NormalSummon of handCardId: CardId
    | SetMonster of handCardId: CardId
    | Tribute of cardId: CardId
    | SelectZone of zoneIndex: int
    | FlipMonster of zoneIndex: int
    | ChangePosition of zoneIndex: int
    | EnterBattlePhase
    | EnterMainPhase2
    | EnterEndPhase
    | Attack of attackerZoneIndex: int * target: AttackTarget
    | PlaceDeckCard of cardId: CardId

type GameEvent =
    | Tributed of cardId: CardId
    | Summoned of cardId: CardId * zoneIndex: int
    | Set of cardId: CardId * zoneIndex: int
    | FlipSummoned of cardId: CardId
    | Flipped of cardId: CardId
    | ChangedPosition of cardId: CardId
    | DeclaredAttack of attackerCardId: CardId * target: AttackTarget
    | Destroyed of cardId: CardId
    | LifePointsLost of player: PlayerId * amount: int
    | LookedAtDeck of player: PlayerId * cardIds: CardId list
    | PlacedOnDeckTop of cardId: CardId

type Events = GameEvent list

type GameEndReason =
    | DeckOut of Loser: PlayerId
    | LifePointsDepleted of Loser: PlayerId

type GameError =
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
    | DefenderNotFound of cardId: CardId
    | CannotAttackOwnMonster of cardId: CardId
    | CardNotOnField of cardId: CardId
    | InvalidPlacedOnDeckTop of cardId: CardId

type SetupError =
    | DeckTooSmall of PlayerId * required: int * actual: int

type CardLocation =
    | InHand of player: PlayerId
    | InMonsterZone of player: PlayerId * zoneIndex: int
    | InGraveyard of player: PlayerId
    | InDeck of player: PlayerId
    | NotFound

and [<NoEquality; NoComparison>] ActionResolution =
    | Resolved of events: Events
    | AwaitingInput of
        events: Events *
        choices: GameAction list *
        continueWith: (GameAction -> Result<ActionResolution, GameError>)

and [<NoEquality; NoComparison>] PendingResolution = {
    choices: GameAction list
    continueWith: GameAction -> Result<ActionResolution, GameError>
}

[<NoEquality; NoComparison>]
type Card = {
    id: CardId
    info: CardInfo

    canNormalSummon: GameState -> bool
    canNormalSet: GameState -> bool
    canFlipSummon: GameState -> bool
    canChangePosition: GameState -> bool
    canAttack: GameState -> bool

    normalSummon: GameState -> Result<ActionResolution, GameError>
    normalSet: GameState -> Result<ActionResolution, GameError>
    flipSummon: GameState -> Result<ActionResolution, GameError>
    changePosition: GameState -> Result<ActionResolution, GameError>
    resolveFlip: GameState -> Result<ActionResolution, GameError>
}

and [<NoEquality; NoComparison>] AdditionalVisibility = {
    lookedCards: Card list
    visibleTo: PlayerId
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
    PlayerTurn: PlayerId
    ActivePlayer: PlayerId
    TurnNumber: int
    Phase: Phase
    Zones: Map<PlayerId, PlayerZones>
    LifePoints: Map<PlayerId, int>
    GameOver: (PlayerId * GameEndReason) option
    PendingResolution: PendingResolution option
    AdditionalVisibility: AdditionalVisibility option
}