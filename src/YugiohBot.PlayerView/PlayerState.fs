namespace YugiohBot.PlayerView

open YugiohBot.Board
open YugiohBot.ValueObjects

[<RequireQualifiedAccess>]
type OpponentMonster =
    | FaceDown
    | Revealed of card: CardData
    | FaceUp of card: CardData * position: Position * attack: int * defense: int * modifications: Modification list

[<RequireQualifiedAccess>]
type ViewerMonster =
    | Set of card: CardData
    | FaceUp of card: CardData * position: Position * attack: int * defense: int * modifications: Modification list

[<RequireQualifiedAccess>]
type OpponentSpellTrap =
    | FaceDown of setOnTurn: int option
    | Revealed of card: CardData * setOnTurn: int option
    | FaceUp of card: CardData * equippedTo: CardId option

[<RequireQualifiedAccess>]
type ViewerSpellTrap =
    | Set of card: CardData * setOnTurn: int option
    | FaceUp of card: CardData * equippedTo: CardId option

type ViewerDeck = {
    Contents: CardData list
    LookingAt: CardData list
}

type OpponentHand = {
    Count: int
    Visible: CardData list
}

type ViewerZones = {
    Hand: CardData list
    MonsterZones: ZoneRow<ViewerMonster>
    SpellTrapZones: ZoneRow<ViewerSpellTrap>
    FieldZone: ViewerSpellTrap option
    Graveyard: CardData list
    Deck: ViewerDeck
}

type OpponentZones = {
    Hand: OpponentHand
    MonsterZones: ZoneRow<OpponentMonster>
    SpellTrapZones: ZoneRow<OpponentSpellTrap>
    FieldZone: OpponentSpellTrap option
    Graveyard: CardData list
    DeckCount: int
}

[<RequireQualifiedAccess>]
type PlayerEvent =
    | Drawn of player: PlayerId * count: Positive<int>
    | Summoned of cardId: CardId * zone: FieldZone * player: PlayerId
    | SpecialSummoned of cardId: CardId * zone: FieldZone * player: PlayerId * position: Position
    | Set of zone: FieldZone * player: PlayerId
    | FlipSummoned of cardId: CardId
    | Flipped of cardId: CardId
    | ChangedPosition of cardId: CardId
    | Tributed of cardId: CardId
    | Activated of cardId: CardId * zone: FieldZone * player: PlayerId
    | Resolved of cardId: CardId
    | DeclaredAttack of attackerCardId: CardId * target: AttackTarget
    | Destroyed of cardId: CardId
    | ReturnedToHand of cardId: CardId
    | Equipped of equipCardId: CardId * monsterCardId: CardId
    | ModificationApplied of monsterCardId: CardId * modification: Modification
    | ModificationRemoved of monsterCardId: CardId * sourceCard: CardId
    | Revealed of cardId: CardId
    | Unrevealed of cardId: CardId
    | LifePointsLost of player: PlayerId * amount: Positive<int>
    | LifePointsGained of player: PlayerId * amount: Positive<int>
    | LookedAtDeck of player: PlayerId * count: Positive<int> * sourceCardId: CardId
    | PlacedOnDeckTop of player: PlayerId
    | TurnEnded
    | GameOver of winner: PlayerId * reason: GameEndReason

[<NoComparison>]
type PlayerState = {
    Viewer: PlayerId
    PlayerTurn: PlayerId
    TurnNumber: Positive<int>
    Phase: Phase
    LifePoints: PlayerPair<int>
    GameOver: (PlayerId * GameEndReason) option
    ViewerZones: ViewerZones
    OpponentZones: OpponentZones
    ChainCardIds: CardId list
    EventHistory: PlayerEvent list
    NormalSummonAvailable: PlayerPair<bool>
}
