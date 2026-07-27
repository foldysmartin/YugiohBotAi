namespace YugiohBot.Duel


open YugiohBot.Board
module GameQueries =
    /// <summary>Locates a card by id across all players' zones.</summary>
    val findCardLocation: DuelState -> CardId -> CardLocation

    /// <summary>Locates a card by id on an effect-evaluation snapshot.</summary>
    val findCardLocationFromGameState: GameState -> CardId -> CardLocation

    /// <summary>Returns the player whose turn is in progress.</summary>
    val playerTurn: DuelState -> PlayerId

    /// <summary>Returns the turn player on an effect-evaluation snapshot.</summary>
    val playerTurnFromGameState: GameState -> PlayerId

    /// <summary>Returns zone data for the answering player.</summary>
    val answeringPlayerZones: DuelState -> PlayerZones

    /// <summary>Returns answering-player zones on an effect-evaluation snapshot.</summary>
    val answeringPlayerZonesFromGameState: GameState -> PlayerZones

    /// <summary>Returns zone data for the player whose turn is in progress.</summary>
    val playerTurnZones: DuelState -> PlayerZones

    /// <summary>Returns turn-player zones on an effect-evaluation snapshot.</summary>
    val playerTurnZonesFromGameState: GameState -> PlayerZones

    val emptyMonsterZoneIndices: PlayerZones -> int list
    val emptySpellTrapZoneIndices: PlayerZones -> int list
    val monstersInZone: PlayerZones -> (int * FieldMonster) list

    /// <summary>Whether the answering player may still normal summon or set this turn.</summary>
    val canNormalSummonOrSet: DuelState -> bool

    /// <summary>Whether the answering player may still normal summon or set on a game snapshot.</summary>
    val canNormalSummonOrSetFromGameState: GameState -> bool

    /// <summary>Whether the duel is in main phase 1 or main phase 2.</summary>
    val isMainPhase: DuelState -> bool

    /// <summary>Whether the snapshot is in a main phase.</summary>
    val isMainPhaseFromGameState: GameState -> bool

    val isBattlePhaseIdle: DuelState -> bool

    /// <summary>Whether the snapshot is in an idle battle step.</summary>
    val isBattlePhaseIdleFromGameState: GameState -> bool

    val spellTrapZoneCount: int
    val isSpellTrapZoneEmpty: PlayerZones -> int -> bool
    val allSpellTrapZonesEmpty: PlayerZones -> bool
    val isFieldZoneEmpty: PlayerZones -> bool
    val monsterStats: FieldMonster -> int * int

    val findFieldMonsterByCardId: DuelState -> CardId -> (PlayerId * int * FieldMonster) option

    /// <summary>Locates a field monster by card id on an effect-evaluation snapshot.</summary>
    val findFieldMonsterByCardIdFromGameState: GameState -> CardId -> (PlayerId * int * FieldMonster) option

    val equippedTo: DuelState -> CardId -> CardId option

    /// <summary>Returns the monster an equip card is attached to on an effect-evaluation snapshot.</summary>
    val equippedToFromGameState: GameState -> CardId -> CardId option

    val equipsOnMonster: DuelState -> CardId -> CardId list

    /// <summary>Returns equip card ids attached to a monster on an effect-evaluation snapshot.</summary>
    val equipsOnMonsterFromGameState: GameState -> CardId -> CardId list
