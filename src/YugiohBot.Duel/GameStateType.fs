namespace YugiohBot.Duel


open YugiohBot.Board
type CardLocation =
    | InHand of player: PlayerId
    | OnField of player: PlayerId * zone: FieldZone
    | InGraveyard of player: PlayerId
    | InDeck of player: PlayerId
    | NotFound

and [<NoEquality; NoComparison>] ActionResolution =
    | Resolvable of resolve: (GameState -> Events)
    | AwaitingInput of
        choices: GameAction list *
        continueWith: (GameAction -> Result<ActionResolution, GameError>)

and [<NoEquality; NoComparison>] PendingResolution =
    | CardInput of
        sourceCardId: CardId *
        choices: GameAction list *
        continueWith: (GameAction -> Result<GameState, GameError>)
    | FastActionWindow of
        choices: GameAction list *
        passStreak: int *
        onClose: (GameState -> GameState) option

and [<NoEquality; NoComparison>] Card = {
    id: CardId
    info: CardInfo

    canNormalSummon: GameState -> bool
    canSet: GameState -> bool
    canAttack: GameState -> bool
    canActivate: GameState -> bool
    canSpecialSummon: GameState -> bool
    specialSummonTributes: GameState -> FieldMonster list

    triggerEffect: GameState -> GameEvent -> ActionResolution
    continuousEffect: GameState -> ActionResolution
}

and VisibilityScope =
    | Private of PlayerId
    | Public

and [<NoEquality; NoComparison>] AdditionalVisibility = {
    card: Card
    scope: VisibilityScope
}

and [<NoEquality; NoComparison>] FieldSpellTrap = {
    Card: Card
    Position: SpellTrapPosition
    SetOnTurn: int option
    EquippedTo: CardId option
    ActivatedOnTurn: int option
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

and [<Sealed; NoEquality; NoComparison>] Chain private (links: (CardId * (GameState -> Events)) list) =
    member _.IsEmpty = List.isEmpty links
    member _.CardIds = links |> List.map fst
    member _.Length = List.length links
    static member Empty = Chain []
    member internal _.Links = links
    static member internal FromLinks links = Chain links

and [<NoEquality; NoComparison>] GameState = {
    PlayerTurn: PlayerId
    ActivePlayer: PlayerId
    TurnNumber: int
    Phase: Phase
    Zones: Map<PlayerId, PlayerZones>
    LifePoints: Map<PlayerId, int>
    GameOver: (PlayerId * GameEndReason) option
    PendingResolution: PendingResolution option
    Chain: Chain
    AdditionalVisibility: AdditionalVisibility list
}
