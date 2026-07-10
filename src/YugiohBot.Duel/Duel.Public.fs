namespace YugiohBot.Duel

type PlayerId =
    | Player1
    | Player2

type Position =
    | FaceUpAttack
    | FaceUpDefense
    | FaceDownDefense

type Attribute =
    | Dark
    | Light
    | Earth
    | Water
    | Fire
    | Wind

type MonsterType =
    | Insect
    | Beast
    | Plant
    | BeastWarrior
    | Warrior
    | Zombie
    | Dragon
    | Dinosaur
    | Fish
    | Machine
    | Fiend
    | Rock
    | Spellcaster
    | Aqua
    | Fairy

type SpellType =
    | Normal
    | Field
    | Equip

type SpellTrapPosition =
    | FaceDown
    | FaceUp

type FieldZone =
    | MonsterZone of index: int
    | SpellTrapZone of index: int
    | FieldSpellZone

type CardId = System.Guid

type Modification =
    | AttackIncrease of amount: int * sourceCard: CardId
    | AttackDecrease of amount: int * sourceCard: CardId
    | DefenseIncrease of amount: int * sourceCard: CardId
    | DefenseDecrease of amount: int * sourceCard: CardId
    | SwapAttackAndDefense of sourceCard: CardId

type CardInfo =
    | Monster of
        name: string * attack: int * defense: int * level: int * monsterType: MonsterType * attribute: Attribute
    | Spell of name: string * spellType: SpellType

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
    | SetSpellTrap of handCardId: CardId
    | Activate of cardId: CardId
    | SelectSpellTrapZone of zoneIndex: int
    | SelectPlayer of player: PlayerId
    | SelectEquipTarget of cardId: CardId

type GameEvent =
    | Tributed of cardId: CardId
    | Summoned of cardId: CardId * zoneIndex: int
    | Set of cardId: CardId * zoneIndex: int
    | FlipSummoned of cardId: CardId
    | Flipped of cardId: CardId
    | ChangedPosition of cardId: CardId
    | DeclaredAttack of attackerCardId: CardId * target: AttackTarget
    | LifePointsLost of player: PlayerId * amount: int
    | LookedAtDeck of player: PlayerId * cardIds: CardId list
    | PlacedOnDeckTop of cardId: CardId
    | Activated of cardId: CardId
    | SpellTrapSet of cardId: CardId * spellTrapZoneIndex: int
    | FieldSpellSet of cardId: CardId
    | LifePointsGained of player: PlayerId * amount: int
    | SentToGraveyard of cardId: CardId
    | ModificationApplied of monsterCardId: CardId * modification: Modification
    | ModificationRemoved of monsterCardId: CardId * sourceCard: CardId
    | TurnEnded
    | Equipped of equipCardId: CardId * monsterCardId: CardId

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
    | NotASpell of cardId: CardId
    | NoEmptySpellTrapZone
    | SpellTrapZoneOccupied of zoneIndex: int
    | SpellTrapZoneEmpty of zoneIndex: int
    | CardNotFaceDown of cardId: CardId
    | CardAlreadyFaceUp of cardId: CardId
    | InvalidEquipTarget of cardId: CardId

type SetupError =
    | DeckTooSmall of PlayerId * required: int * actual: int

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

    /// <summary>
    /// This is used to activate a card.
    /// </summary>
    /// <returns>The action resolution of the activation.</returns>
    activate: GameState -> Result<ActionResolution, GameError>

    /// <summary>
    /// This is used to destroy a card.
    /// </summary>
    /// <returns>The action resolution of the destruction.</returns>
    destroy: GameState -> ActionResolution

    /// <summary>
    /// Resolves ongoing effects triggered by a single game event.
    /// Called after each applied event for every card on the field;
    /// returned events are folded immediately and may trigger further continuous effects.
    /// </summary>
    /// <returns>The action resolution of the effects that are ongoing.</returns>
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
