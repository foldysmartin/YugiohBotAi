namespace YugiohBot.Duel


open YugiohBot.Board
module GameQueries =
    let findCardLocation (state: DuelState) (cardId: CardId) =
        GameQueriesImpl.findCardLocation state cardId

    let findCardLocationFromGameState (state: GameState) (cardId: CardId) =
        GameQueriesImpl.findCardLocationFromGameState state cardId

    let playerTurn (state: DuelState) = GameQueriesImpl.playerTurn state

    let playerTurnFromGameState (state: GameState) = GameQueriesImpl.playerTurnFromGameState state

    let answeringPlayerZones (state: DuelState) = GameQueriesImpl.answeringPlayerZones state

    let answeringPlayerZonesFromGameState (state: GameState) = GameQueriesImpl.answeringPlayerZonesFromGameState state

    let playerTurnZones (state: DuelState) = GameQueriesImpl.playerTurnZones state

    let playerTurnZonesFromGameState (state: GameState) = GameQueriesImpl.playerTurnZonesFromGameState state

    let emptyMonsterZoneIndices zones = GameQueriesImpl.emptyMonsterZoneIndices zones
    let emptySpellTrapZoneIndices zones = GameQueriesImpl.emptySpellTrapZoneIndices zones
    let monstersInZone zones = GameQueriesImpl.monstersInZone zones

    let canNormalSummonOrSet (state: DuelState) = GameQueriesImpl.canNormalSummonOrSet state

    let canNormalSummonOrSetFromGameState (state: GameState) = GameQueriesImpl.canNormalSummonOrSetFromGameState state

    let isMainPhase (state: DuelState) = GameQueriesImpl.isMainPhase state

    let isMainPhaseFromGameState (state: GameState) = GameQueriesImpl.isMainPhaseFromGameState state

    let isBattlePhaseIdle (state: DuelState) = GameQueriesImpl.isBattlePhaseIdle state

    let isBattlePhaseIdleFromGameState (state: GameState) = GameQueriesImpl.isBattlePhaseIdleFromGameState state

    let spellTrapZoneCount = GameQueriesImpl.spellTrapZoneCount
    let isSpellTrapZoneEmpty zones zoneIndex = GameQueriesImpl.isSpellTrapZoneEmpty zones zoneIndex
    let allSpellTrapZonesEmpty zones = GameQueriesImpl.allSpellTrapZonesEmpty zones
    let isFieldZoneEmpty zones = GameQueriesImpl.isFieldZoneEmpty zones
    let monsterStats monster = GameQueriesImpl.monsterStats monster

    let findFieldMonsterByCardId (state: DuelState) (cardId: CardId) =
        GameQueriesImpl.findFieldMonsterByCardId state cardId

    let findFieldMonsterByCardIdFromGameState (state: GameState) (cardId: CardId) =
        GameQueriesImpl.findFieldMonsterByCardIdFromGameState state cardId

    let equippedTo (state: DuelState) (equipCardId: CardId) = GameQueriesImpl.equippedTo state equipCardId

    let equippedToFromGameState (state: GameState) (equipCardId: CardId) =
        GameQueriesImpl.equippedToFromGameState state equipCardId

    let equipsOnMonster (state: DuelState) (monsterCardId: CardId) =
        GameQueriesImpl.equipsOnMonster state monsterCardId

    let equipsOnMonsterFromGameState (state: GameState) (monsterCardId: CardId) =
        GameQueriesImpl.equipsOnMonsterFromGameState state monsterCardId
