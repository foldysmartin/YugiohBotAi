namespace YugiohBot.Duel


open YugiohBot.Board
type [<NoEquality; NoComparison>] CardEffects = {
    canNormalSummon: Board.BoardState -> bool
    canSet: Board.BoardState -> bool
    canAttack: Board.BoardState -> bool
    canActivate: Board.BoardState -> bool
    canSpecialSummon: Board.BoardState -> bool
    specialSummonTributes: Board.BoardState -> Board.FieldMonster list
    triggerEffect: Board.BoardState -> Event -> ActionResolution
    continuousEffect: Board.BoardState -> ActionResolution
}

and [<NoEquality; NoComparison>] Card = {
    Data: CardData
    Effects: CardEffects
}

and [<NoEquality; NoComparison>] ActionResolution =
    | Resolvable of resolve: (Board.BoardState -> Events)
    | AwaitingInput of
        choices: Action list *
        continueWith: (Action -> Result<ActionResolution, DuelError>)

and WindowKind =
    | TurnPlayerFast
    | OpponentFast

and [<NoEquality; NoComparison>] PendingResolution =
    | CardInput of
        sourceCardId: CardId *
        choices: Action list *
        continueWith: (GameState -> Action -> Result<GameState, DuelError>)
    | FastActionWindow of
        kind: WindowKind *
        choices: Action list *
        afterChain: (GameState -> Result<GameState, DuelError>) *
        continueWith: (GameState -> Action -> Result<GameState, DuelError>)

and [<Sealed; NoEquality; NoComparison>] Chain private (links: (CardId * (Board.BoardState -> Events)) list) =
    member _.IsEmpty = List.isEmpty links
    member _.CardIds = links |> List.map fst
    member _.Length = List.length links
    static member Empty = Chain []
    member internal _.Links = links
    static member internal FromLinks links = Chain links

and [<NoEquality; NoComparison>] GameState = {
    PlayerTurn: PlayerId
    AnsweringPlayer: PlayerId
    TurnNumber: int
    Phase: Phase
    Zones: PlayerPair<Board.PlayerZones>
    LifePoints: PlayerPair<int>
    GameOver: (PlayerId * GameEndReason) option
    PendingResolution: PendingResolution option
    Chain: Chain
    AdditionalVisibility: Board.AdditionalVisibility list
    Effects: Map<CardId, CardEffects>
}
