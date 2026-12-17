namespace YugiohBot.Duel


open YugiohBot.Board
module Duel =
    let createGame rng firstPlayer player1Deck player2Deck =
        Game.createGame rng firstPlayer player1Deck player2Deck

    let createOnGoingGame rng player1Cards player2Cards state =
        Game.createOnGoingGame rng player1Cards player2Cards state

    let actions state = Game.actions state

    let apply state action = Game.apply state action

    let answeringPlayer state = DuelStateAccess.answeringPlayer state

    let eventHistory state = DuelStateAccess.eventHistory state
