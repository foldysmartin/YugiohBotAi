namespace YugiohBot.Duel

[<AutoOpen>]
module Duel =
    let createGame = Game.createGame
    let actions = Game.actions
    let apply = Game.apply

module GameQueries =
    let findCardLocation = GameQueriesImpl.findCardLocation
    let activePlayer = GameQueriesImpl.activePlayer
    let playerTurn = GameQueriesImpl.playerTurn
    let activePlayerZones = GameQueriesImpl.activePlayerZones
    let playerTurnZones = GameQueriesImpl.playerTurnZones
    let emptyMonsterZoneIndices = GameQueriesImpl.emptyMonsterZoneIndices
    let emptySpellTrapZoneIndices = GameQueriesImpl.emptySpellTrapZoneIndices
    let monstersInZone = GameQueriesImpl.monstersInZone
    let canNormalSummonOrSet = GameQueriesImpl.canNormalSummonOrSet
    let isMainPhase = GameQueriesImpl.isMainPhase
    let isBattlePhaseIdle = GameQueriesImpl.isBattlePhaseIdle
    let spellTrapZoneCount = GameQueriesImpl.spellTrapZoneCount
    let isSpellTrapZoneEmpty = GameQueriesImpl.isSpellTrapZoneEmpty
    let allSpellTrapZonesEmpty = GameQueriesImpl.allSpellTrapZonesEmpty
    let isFieldZoneEmpty = GameQueriesImpl.isFieldZoneEmpty
    let monsterStats = GameQueriesImpl.monsterStats
    let findFieldMonsterByCardId = GameQueriesImpl.findFieldMonsterByCardId
    let equippedTo = GameQueriesImpl.equippedTo
    let equipsOnMonster = GameQueriesImpl.equipsOnMonster
