namespace YugiohBot.Duel

module internal Game =

    open YugiohBot.Duel

    let private openingHandSize = 5

    let private opponentOf = function
        | Player1 -> Player2
        | Player2 -> Player1

    let createGame (firstPlayer: PlayerId) (player1Deck: Card list) (player2Deck: Card list) : Result<GameState, SetupError> =
        let validateDeck playerId deck =
            let count = List.length deck
            if count < openingHandSize then
                Error (DeckTooSmall (playerId, openingHandSize, count))
            else
                Ok deck

        match validateDeck Player1 player1Deck with
        | Error e -> Error e
        | Ok p1Deck ->
            match validateDeck Player2 player2Deck with
            | Error e -> Error e
            | Ok p2Deck ->
                let p1Hand, p1Rest = List.splitAt openingHandSize p1Deck
                let p2Hand, p2Rest = List.splitAt openingHandSize p2Deck

                Ok {
                    ActivePlayer = firstPlayer
                    TurnNumber = 1
                    Phase = StandbyPhase
                    Zones =
                        Map.ofList [
                            Player1, { Deck = p1Rest; Hand = p1Hand }
                            Player2, { Deck = p2Rest; Hand = p2Hand }
                        ]
                    GameOver = None
                }

    let actions (state: GameState) : GameAction list =
        match state.GameOver with
        | Some _ -> []
        | None ->
            match state.Phase with
            | DrawPhase -> [ Draw ]
            | StandbyPhase -> [ EndPhase ]
            | MainPhase -> []

    let apply (state: GameState) (action: GameAction) : Result<GameState, GameError> =
        if state.GameOver.IsSome then
            Error GameIsOver
        elif not (List.contains action (actions state)) then
            Error (ActionNotAvailable action)
        else
            match action with
            | EndPhase ->
                Ok { state with Phase = MainPhase }
            | Draw ->
                let activePlayer = state.ActivePlayer
                let zones = state.Zones.[activePlayer]

                match zones.Deck with
                | [] ->
                    Ok {
                        state with
                            GameOver = Some (opponentOf activePlayer, DeckOut activePlayer)
                    }
                | card :: restDeck ->
                    let updatedZones =
                        state.Zones
                        |> Map.add activePlayer { Deck = restDeck; Hand = card :: zones.Hand }

                    Ok { state with Phase = StandbyPhase; Zones = updatedZones }
