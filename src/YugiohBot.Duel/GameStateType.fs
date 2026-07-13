namespace YugiohBot.Duel

type CardLocation =
    | InHand of player: PlayerId
    | OnField of player: PlayerId * zone: FieldZone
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
    canActivate: GameState -> bool
    canSetSpellTrap: GameState -> bool

    normalSummon: GameState -> Result<ActionResolution, GameError>
    normalSet: GameState -> Result<ActionResolution, GameError>
    flipSummon: GameState -> Result<ActionResolution, GameError>
    changePosition: GameState -> Result<ActionResolution, GameError>
    resolveFlip: GameState -> Result<ActionResolution, GameError>
    resolveChangeToAttack: GameState -> Result<ActionResolution, GameError>
    resolveChangeToDefense: GameState -> Result<ActionResolution, GameError>

    activate: GameState -> Result<ActionResolution, GameError>
    onDestroyed: GameState -> ActionResolution
    onTributed: GameState -> ActionResolution
    continuousEffect: GameState -> GameEvent -> ActionResolution
}

and [<NoEquality; NoComparison>] AdditionalVisibility = {
    lookedCards: Card list
    visibleTo: PlayerId
}

and [<NoEquality; NoComparison>] FieldSpellTrap = {
    Card: Card
    Position: SpellTrapPosition
    SetOnTurn: int option
    EquippedTo: CardId option
}

and [<NoEquality; NoComparison>] FieldMonster = {
    Card: Card
    Position: Position
    SummonedOnTurn: int
    PositionChangedOnTurn: int option
    AttackedOnTurn: int option
    Modifications: Modification list
}

and [<NoEquality; NoComparison>] PlayerZones = {
    Deck: Card list
    Hand: Card list
    MonsterZones: FieldMonster option list
    SpellTrapZones: FieldSpellTrap option list
    FieldZone: FieldSpellTrap option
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
