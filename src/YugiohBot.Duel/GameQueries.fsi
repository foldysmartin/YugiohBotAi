namespace YugiohBot.Duel


open YugiohBot.Board
module GameQueries =
    /// <summary>Locates a card by id across all players' zones.</summary>
    /// <param name="state">Current duel state.</param>
    /// <param name="cardId">Card instance to find.</param>
    /// <returns><see cref="T:YugiohBot.Duel.CardLocation"/> describing where the card resides, or <c>NotFound</c>.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.GameQueries.findFieldMonsterByCardId(YugiohBot.Duel.GameState,YugiohBot.Board.CardId)"/>
    val findCardLocation: GameState -> CardId -> CardLocation

    /// <summary>Returns the player who may act on chained or pending choices.</summary>
    /// <param name="state">Current duel state.</param>
    /// <returns>The <see cref="T:YugiohBot.Board.PlayerId"/> of the active player.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.GameQueries.playerTurn(YugiohBot.Duel.GameState)"/>
    val activePlayer: GameState -> PlayerId

    /// <summary>Returns the player whose turn is in progress.</summary>
    /// <param name="state">Current duel state.</param>
    /// <returns>The <see cref="T:YugiohBot.Board.PlayerId"/> whose turn it is.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.GameQueries.activePlayer(YugiohBot.Duel.GameState)"/>
    val playerTurn: GameState -> PlayerId

    /// <summary>Returns zone data for the active player.</summary>
    /// <param name="state">Current duel state.</param>
    /// <returns><see cref="T:YugiohBot.Duel.PlayerZones"/> for <see cref="M:YugiohBot.Duel.GameQueries.activePlayer(YugiohBot.Duel.GameState)"/>.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    val activePlayerZones: GameState -> PlayerZones

    /// <summary>Returns zone data for the player whose turn is in progress.</summary>
    /// <param name="state">Current duel state.</param>
    /// <returns><see cref="T:YugiohBot.Duel.PlayerZones"/> for <see cref="M:YugiohBot.Duel.GameQueries.playerTurn(YugiohBot.Duel.GameState)"/>.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    val playerTurnZones: GameState -> PlayerZones

    /// <summary>Lists empty monster zone indices for a player's zones.</summary>
    /// <param name="zones">Player zone snapshot.</param>
    /// <returns>Indices of unoccupied monster zones.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    val emptyMonsterZoneIndices: PlayerZones -> int list

    /// <summary>Lists empty spell/trap zone indices for a player's zones.</summary>
    /// <param name="zones">Player zone snapshot.</param>
    /// <returns>Indices of unoccupied spell/trap zones.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    val emptySpellTrapZoneIndices: PlayerZones -> int list

    /// <summary>Lists monsters currently in monster zones with their indices.</summary>
    /// <param name="zones">Player zone snapshot.</param>
    /// <returns>Pairs of zone index and <see cref="T:YugiohBot.Duel.FieldMonster"/>.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.GameQueries.findFieldMonsterByCardId(YugiohBot.Duel.GameState,YugiohBot.Board.CardId)"/>
    val monstersInZone: PlayerZones -> (int * FieldMonster) list

    /// <summary>Whether the active player may still normal summon or set this turn.</summary>
    /// <param name="state">Current duel state.</param>
    /// <returns><c>true</c> when normal summon/set is still available; otherwise <c>false</c>.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    val canNormalSummonOrSet: GameState -> bool

    /// <summary>Whether the duel is in main phase 1 or main phase 2.</summary>
    /// <param name="state">Current duel state.</param>
    /// <returns><c>true</c> during a main phase; otherwise <c>false</c>.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.GameQueries.isBattlePhaseIdle(YugiohBot.Duel.GameState)"/>
    val isMainPhase: GameState -> bool

    /// <summary>Whether the battle phase is idle and ready for attack declarations.</summary>
    /// <param name="state">Current duel state.</param>
    /// <returns><c>true</c> during the battle step; otherwise <c>false</c>.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.GameQueries.isMainPhase(YugiohBot.Duel.GameState)"/>
    val isBattlePhaseIdle: GameState -> bool

    /// <summary>Number of spell/trap zones per player.</summary>
    /// <returns>Fixed spell/trap zone count for the engine.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    val spellTrapZoneCount: int

    /// <summary>Whether a specific spell/trap zone index is empty.</summary>
    /// <param name="zones">Player zone snapshot.</param>
    /// <param name="zoneIndex">Spell/trap zone index to inspect.</param>
    /// <returns><c>true</c> when the zone is empty; otherwise <c>false</c>.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.GameQueries.allSpellTrapZonesEmpty(YugiohBot.Duel.PlayerZones)"/>
    val isSpellTrapZoneEmpty: PlayerZones -> int -> bool

    /// <summary>Whether every spell/trap zone is empty for a player.</summary>
    /// <param name="zones">Player zone snapshot.</param>
    /// <returns><c>true</c> when all spell/trap zones are empty; otherwise <c>false</c>.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.GameQueries.isFieldZoneEmpty(YugiohBot.Duel.PlayerZones)"/>
    val allSpellTrapZonesEmpty: PlayerZones -> bool

    /// <summary>Whether the field spell zone is empty for a player.</summary>
    /// <param name="zones">Player zone snapshot.</param>
    /// <returns><c>true</c> when no field spell is set; otherwise <c>false</c>.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    val isFieldZoneEmpty: PlayerZones -> bool

    /// <summary>Computes effective attack and defense for a field monster including modifications.</summary>
    /// <param name="monster">Field monster with modifications applied.</param>
    /// <returns>Attack and defense values after stat adjustments.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    val monsterStats: FieldMonster -> int * int

    /// <summary>Finds a field monster by card id across both players.</summary>
    /// <param name="state">Current duel state.</param>
    /// <param name="cardId">Monster card instance to find.</param>
    /// <returns>Owner, zone index, and <see cref="T:YugiohBot.Duel.FieldMonster"/> when found; otherwise <c>None</c>.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.GameQueries.findCardLocation(YugiohBot.Duel.GameState,YugiohBot.Board.CardId)"/>
    val findFieldMonsterByCardId: GameState -> CardId -> (PlayerId * int * FieldMonster) option

    /// <summary>Returns the monster a given equip spell is attached to.</summary>
    /// <param name="state">Current duel state.</param>
    /// <param name="equipCardId">Equip spell card instance.</param>
    /// <returns>Equipped monster <see cref="T:YugiohBot.Board.CardId"/> when attached; otherwise <c>None</c>.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.GameQueries.equipsOnMonster(YugiohBot.Duel.GameState,YugiohBot.Board.CardId)"/>
    val equippedTo: GameState -> CardId -> CardId option

    /// <summary>Lists equip spells currently attached to a monster.</summary>
    /// <param name="state">Current duel state.</param>
    /// <param name="monsterCardId">Monster card instance to inspect.</param>
    /// <returns>Equip spell <see cref="T:YugiohBot.Board.CardId"/> values attached to the monster.</returns>
    /// <remarks>Delegates to internal query implementation.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.GameQueries.equippedTo(YugiohBot.Duel.GameState,YugiohBot.Board.CardId)"/>
    val equipsOnMonster: GameState -> CardId -> CardId list
