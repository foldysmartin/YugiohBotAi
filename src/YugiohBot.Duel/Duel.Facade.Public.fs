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
    let opponent = GameQueriesImpl.opponent
    let emptyMonsterZoneIndices = GameQueriesImpl.emptyMonsterZoneIndices
    let monstersInZone = GameQueriesImpl.monstersInZone
    let monsterStats = GameQueriesImpl.monsterStats
    let canNormalSummonOrSet = GameQueriesImpl.canNormalSummonOrSet
    let isMainPhase = GameQueriesImpl.isMainPhase
    let isBattlePhase = GameQueriesImpl.isBattlePhase
    let isBattlePhaseIdle = GameQueriesImpl.isBattlePhaseIdle
