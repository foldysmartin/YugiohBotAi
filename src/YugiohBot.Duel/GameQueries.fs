namespace YugiohBot.Duel


open YugiohBot.Board
module GameQueries =
    let findCardLocation state cardId = GameQueriesImpl.findCardLocation state cardId
    let activePlayer state = GameQueriesImpl.activePlayer state
    let playerTurn state = GameQueriesImpl.playerTurn state
    let activePlayerZones state = GameQueriesImpl.activePlayerZones state
    let playerTurnZones state = GameQueriesImpl.playerTurnZones state
    let emptyMonsterZoneIndices zones = GameQueriesImpl.emptyMonsterZoneIndices zones
    let emptySpellTrapZoneIndices zones = GameQueriesImpl.emptySpellTrapZoneIndices zones
    let monstersInZone zones = GameQueriesImpl.monstersInZone zones
    let canNormalSummonOrSet state = GameQueriesImpl.canNormalSummonOrSet state
    let isMainPhase state = GameQueriesImpl.isMainPhase state
    let isBattlePhaseIdle state = GameQueriesImpl.isBattlePhaseIdle state
    let spellTrapZoneCount = GameQueriesImpl.spellTrapZoneCount
    let isSpellTrapZoneEmpty zones zoneIndex = GameQueriesImpl.isSpellTrapZoneEmpty zones zoneIndex
    let allSpellTrapZonesEmpty zones = GameQueriesImpl.allSpellTrapZonesEmpty zones
    let isFieldZoneEmpty zones = GameQueriesImpl.isFieldZoneEmpty zones
    let monsterStats monster = GameQueriesImpl.monsterStats monster
    let findFieldMonsterByCardId state cardId = GameQueriesImpl.findFieldMonsterByCardId state cardId
    let equippedTo state equipCardId = GameQueriesImpl.equippedTo state equipCardId
    let equipsOnMonster state monsterCardId = GameQueriesImpl.equipsOnMonster state monsterCardId
