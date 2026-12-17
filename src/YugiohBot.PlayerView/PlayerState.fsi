namespace YugiohBot.PlayerView

open YugiohBot.Board
open YugiohBot.ValueObjects

/// <summary>An opponent's monster zone occupant as the viewer sees it.</summary>
/// <seealso cref="T:YugiohBot.PlayerView.OpponentZones"/>
[<RequireQualifiedAccess>]
type OpponentMonster =
    /// <summary>A face-down monster; its card data is hidden.</summary>
    | FaceDown
    /// <summary>A face-down monster whose card is currently revealed to both players.</summary>
    | Revealed of card: CardData
    /// <summary>A face-up monster with its effective attack and defense.</summary>
    /// <param name="card">The monster card.</param>
    /// <param name="position">Face-up attack or face-up defense.</param>
    /// <param name="attack">Effective attack after modifications.</param>
    /// <param name="defense">Effective defense after modifications.</param>
    /// <param name="modifications">Stat modifications currently applied.</param>
    | FaceUp of card: CardData * position: Position * attack: int * defense: int * modifications: Modification list

/// <summary>One of the viewer's own monster zone occupants.</summary>
/// <seealso cref="T:YugiohBot.PlayerView.ViewerZones"/>
[<RequireQualifiedAccess>]
type ViewerMonster =
    /// <summary>A monster the viewer set face-down; the viewer still knows the card.</summary>
    | Set of card: CardData
    /// <summary>A face-up monster with its effective attack and defense.</summary>
    /// <param name="card">The monster card.</param>
    /// <param name="position">Face-up attack or face-up defense.</param>
    /// <param name="attack">Effective attack after modifications.</param>
    /// <param name="defense">Effective defense after modifications.</param>
    /// <param name="modifications">Stat modifications currently applied.</param>
    | FaceUp of card: CardData * position: Position * attack: int * defense: int * modifications: Modification list

/// <summary>An opponent's spell/trap or field zone occupant as the viewer sees it.</summary>
/// <seealso cref="T:YugiohBot.PlayerView.OpponentZones"/>
[<RequireQualifiedAccess>]
type OpponentSpellTrap =
    /// <summary>A face-down spell or trap; its card data is hidden.</summary>
    /// <param name="setOnTurn">Turn number when it was set, if known.</param>
    | FaceDown of setOnTurn: int option
    /// <summary>A face-down spell or trap whose card is currently revealed to both players.</summary>
    /// <param name="card">The revealed card.</param>
    /// <param name="setOnTurn">Turn number when it was set, if known.</param>
    | Revealed of card: CardData * setOnTurn: int option
    /// <summary>A face-up spell or trap.</summary>
    /// <param name="card">The card.</param>
    /// <param name="equippedTo">The monster it is equipped to, for an equip spell.</param>
    | FaceUp of card: CardData * equippedTo: CardId option

/// <summary>One of the viewer's own spell/trap or field zone occupants.</summary>
/// <seealso cref="T:YugiohBot.PlayerView.ViewerZones"/>
[<RequireQualifiedAccess>]
type ViewerSpellTrap =
    /// <summary>A spell or trap the viewer set face-down.</summary>
    /// <param name="card">The card.</param>
    /// <param name="setOnTurn">Turn number when it was set, if known.</param>
    | Set of card: CardData * setOnTurn: int option
    /// <summary>A face-up spell or trap.</summary>
    /// <param name="card">The card.</param>
    /// <param name="equippedTo">The monster it is equipped to, for an equip spell.</param>
    | FaceUp of card: CardData * equippedTo: CardId option

/// <summary>The viewer's own deck: contents without order, plus cards pulled out by a pending look.</summary>
type ViewerDeck = {
    /// <summary>Cards in the deck, unordered; excludes cards currently pulled out by a look.</summary>
    Contents: CardData list
    /// <summary>Cards pulled out by a pending deck look, in the order the viewer placed them so far.</summary>
    LookingAt: CardData list
}

/// <summary>The opponent's hand: a count plus any cards the viewer may currently see.</summary>
type OpponentHand = {
    /// <summary>Number of cards in the opponent's hand.</summary>
    Count: int
    /// <summary>Hand cards visible to the viewer right now; empty when none.</summary>
    Visible: CardData list
}

/// <summary>The viewer's own zones, with full card data.</summary>
/// <seealso cref="T:YugiohBot.PlayerView.PlayerState"/>
type ViewerZones = {
    /// <summary>Cards in the viewer's hand.</summary>
    Hand: CardData list
    /// <summary>The viewer's five monster zones.</summary>
    MonsterZones: ZoneRow<ViewerMonster>
    /// <summary>The viewer's five spell/trap zones.</summary>
    SpellTrapZones: ZoneRow<ViewerSpellTrap>
    /// <summary>The viewer's field spell zone.</summary>
    FieldZone: ViewerSpellTrap option
    /// <summary>The viewer's graveyard in board order.</summary>
    Graveyard: CardData list
    /// <summary>The viewer's deck.</summary>
    Deck: ViewerDeck
}

/// <summary>The opponent's zones, with hidden cards redacted.</summary>
/// <seealso cref="T:YugiohBot.PlayerView.PlayerState"/>
type OpponentZones = {
    /// <summary>The opponent's hand as a count plus visible cards.</summary>
    Hand: OpponentHand
    /// <summary>The opponent's five monster zones.</summary>
    MonsterZones: ZoneRow<OpponentMonster>
    /// <summary>The opponent's five spell/trap zones.</summary>
    SpellTrapZones: ZoneRow<OpponentSpellTrap>
    /// <summary>The opponent's field spell zone; a face-down field spell stays hidden.</summary>
    FieldZone: OpponentSpellTrap option
    /// <summary>The opponent's graveyard in board order.</summary>
    Graveyard: CardData list
    /// <summary>Deck size including cards currently pulled out by a look.</summary>
    DeckCount: int
}

/// <summary>A board event as the viewer observed it.</summary>
/// <remarks>
/// Mirrors <see cref="T:YugiohBot.Board.Event"/> without phase-entry and damage-timing events, and
/// with the card ids of set cards and looked or replaced deck cards removed.
/// </remarks>
[<RequireQualifiedAccess>]
type PlayerEvent =
    /// <summary>A player drew cards.</summary>
    | Drawn of player: PlayerId * count: Positive<int>
    /// <summary>A monster was normal summoned.</summary>
    | Summoned of cardId: CardId * zone: FieldZone * player: PlayerId
    /// <summary>A monster was special summoned.</summary>
    | SpecialSummoned of cardId: CardId * zone: FieldZone * player: PlayerId * position: Position
    /// <summary>A card was set face-down; which card is not observable.</summary>
    | Set of zone: FieldZone * player: PlayerId
    /// <summary>A monster was flip summoned.</summary>
    | FlipSummoned of cardId: CardId
    /// <summary>A monster was flipped face-up.</summary>
    | Flipped of cardId: CardId
    /// <summary>A monster changed battle position.</summary>
    | ChangedPosition of cardId: CardId
    /// <summary>A monster was tributed.</summary>
    | Tributed of cardId: CardId
    /// <summary>A spell or trap was activated.</summary>
    | Activated of cardId: CardId * zone: FieldZone * player: PlayerId
    /// <summary>A chain link finished resolving.</summary>
    | Resolved of cardId: CardId
    /// <summary>A monster declared an attack.</summary>
    | DeclaredAttack of attackerCardId: CardId * target: AttackTarget
    /// <summary>A card was destroyed.</summary>
    | Destroyed of cardId: CardId
    /// <summary>A monster returned to its owner's hand.</summary>
    | ReturnedToHand of cardId: CardId
    /// <summary>An equip card was attached to a monster.</summary>
    | Equipped of equipCardId: CardId * monsterCardId: CardId
    /// <summary>A stat modification was applied to a monster.</summary>
    | ModificationApplied of monsterCardId: CardId * modification: Modification
    /// <summary>Stat modifications from one source were removed from a monster.</summary>
    | ModificationRemoved of monsterCardId: CardId * sourceCard: CardId
    /// <summary>A field card was revealed to both players.</summary>
    | Revealed of cardId: CardId
    /// <summary>A reveal ended.</summary>
    | Unrevealed of cardId: CardId
    /// <summary>A player lost life points.</summary>
    | LifePointsLost of player: PlayerId * amount: Positive<int>
    /// <summary>A player gained life points.</summary>
    | LifePointsGained of player: PlayerId * amount: Positive<int>
    /// <summary>A player looked at cards from the top of their deck; which cards is not observable.</summary>
    /// <param name="player">The player whose deck was looked at.</param>
    /// <param name="count">How many cards were looked at.</param>
    /// <param name="sourceCardId">The card whose effect made the look.</param>
    | LookedAtDeck of player: PlayerId * count: Positive<int> * sourceCardId: CardId
    /// <summary>A looked card went back on top of its owner's deck; which card is not observable.</summary>
    | PlacedOnDeckTop of player: PlayerId
    /// <summary>The turn passed to the other player.</summary>
    | TurnEnded
    /// <summary>The duel ended.</summary>
    | GameOver of winner: PlayerId * reason: GameEndReason

/// <summary>Redacted view of a duel from one player's perspective.</summary>
/// <remarks>
/// Built by <see cref="M:YugiohBot.PlayerView.PlayerView.project(YugiohBot.Board.PlayerId,YugiohBot.Duel.DuelState)"/>.
/// Holds only what <see cref="P:YugiohBot.PlayerView.PlayerState.Viewer"/> may observe; structural equality, no comparison.
/// </remarks>
[<NoComparison>]
type PlayerState = {
    /// <summary>The player this view belongs to.</summary>
    Viewer: PlayerId
    /// <summary>The player whose turn it is.</summary>
    PlayerTurn: PlayerId
    /// <summary>The current turn number.</summary>
    TurnNumber: Positive<int>
    /// <summary>The current phase.</summary>
    Phase: Phase
    /// <summary>Both players' life points.</summary>
    LifePoints: PlayerPair<int>
    /// <summary>Winner and reason once the duel has ended.</summary>
    GameOver: (PlayerId * GameEndReason) option
    /// <summary>The viewer's own zones.</summary>
    ViewerZones: ViewerZones
    /// <summary>The opponent's zones, redacted.</summary>
    OpponentZones: OpponentZones
    /// <summary>Activation card ids on the chain in link order; index 0 is Chain Link 1.</summary>
    ChainCardIds: CardId list
    /// <summary>Observed board events since duel start, oldest first.</summary>
    EventHistory: PlayerEvent list
    /// <summary>Whether each player may still normal summon or set this turn.</summary>
    NormalSummonAvailable: PlayerPair<bool>
}
