namespace YugiohBot.Board

open YugiohBot.Board.Board

module BoardQueries =
    /// <summary>Card location on the board snapshot.</summary>
    type BoardCardLocation =
        /// <summary>Card is in the specified player's hand.</summary>
        | InHand of player: PlayerId
        /// <summary>Card is on the field in the specified player's zone.</summary>
        | OnField of player: PlayerId * zone: FieldZone
        /// <summary>Card is in the specified player's graveyard.</summary>
        | InGraveyard of player: PlayerId
        /// <summary>Card is in the specified player's deck.</summary>
        | InDeck of player: PlayerId

    /// <summary>Returns the player whose turn is in progress.</summary>
    val playerTurn: BoardState -> PlayerId

    /// <summary>Returns zone data for the named answering player.</summary>
    val answeringPlayerZones: answeringPlayer: PlayerId -> BoardState -> PlayerZones

    /// <summary>Returns zone data for the player whose turn is in progress.</summary>
    val playerTurnZones: BoardState -> PlayerZones

    /// <summary>Locates a card by id across all players' zones.</summary>
    val findCardLocation: BoardState -> CardId -> BoardCardLocation option

    /// <summary>Whether the answering player may still normal summon or set this turn.</summary>
    val canNormalSummonOrSet: answeringPlayer: PlayerId -> BoardState -> bool

    /// <summary>Whether the board is in main phase 1 or main phase 2.</summary>
    val isMainPhase: BoardState -> bool

    /// <summary>Whether the board is in an idle battle step.</summary>
    val isBattlePhaseIdle: BoardState -> bool

    /// <summary>Whether the field spell zone is empty.</summary>
    val isFieldZoneEmpty: PlayerZones -> bool

    /// <summary>Calculates effective ATK and DEF after modifications.</summary>
    val monsterStats: FieldMonster -> int * int

    /// <summary>Locates a field monster by card id.</summary>
    val findFieldMonsterByCardId: BoardState -> CardId -> (PlayerId * int * FieldMonster) option

    /// <summary>Returns the monster card id an equip card is attached to, if any.</summary>
    val equippedTo: BoardState -> CardId -> CardId option

    /// <summary>Returns equip card ids attached to a monster.</summary>
    val equipsOnMonster: BoardState -> CardId -> CardId list
