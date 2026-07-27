namespace YugiohBot.Duel


open YugiohBot.Board
module Duel =
    let createGame rng firstPlayer player1Deck player2Deck =
        Game.createGame rng firstPlayer player1Deck player2Deck

    let actions state = Game.actions state

    let apply state action = Game.apply state action

    let answeringPlayer state = DuelStateAccess.answeringPlayer state
