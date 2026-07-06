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
    let monstersInZone = GameQueriesImpl.monstersInZone
    let canNormalSummonOrSet = GameQueriesImpl.canNormalSummonOrSet
    let isBattlePhaseIdle = GameQueriesImpl.isBattlePhaseIdle
