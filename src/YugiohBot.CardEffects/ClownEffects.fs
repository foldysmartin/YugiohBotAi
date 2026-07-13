namespace YugiohBot.CardEffects

module internal ClownEffects =

    open YugiohBot.Duel

    let private opponentOf = function
        | Player1 -> Player2
        | Player2 -> Player1

    let private opponentMonsterTargetActions (state: GameState) : GameAction list =
        let opponent = opponentOf state.ActivePlayer

        state.Zones.[opponent].MonsterZones
        |> List.choose id
        |> List.map (fun fieldMonster -> SelectTarget (Target.Card fieldMonster.Card.id))

    let private continueSelectOpponentMonster
        (activationState: GameState)
        (resolveTarget: CardId -> ActionResolution)
        (action: GameAction)
        : Result<ActionResolution, GameError> =
        match action with
        | SelectTarget (Target.Card targetId) ->
            match GameQueries.findFieldMonsterByCardId activationState targetId with
            | Some (player, _, _) when player = opponentOf activationState.ActivePlayer ->
                Ok (resolveTarget targetId)
            | _ -> Error (InvalidSelectTarget (Target.Card targetId))
        | SelectTarget target -> Error (InvalidSelectTarget target)
        | action -> Error (ActionNotAvailable action)

    let private awaitingOpponentMonsterInput
        (state: GameState)
        (resolveTarget: CardId -> ActionResolution)
        : Result<ActionResolution, GameError> =
        match opponentMonsterTargetActions state with
        | [] -> Ok (ActionResolution.Resolved [])
        | choices ->
            Ok (
                ActionResolution.AwaitingInput (
                    [],
                    choices,
                    fun action -> continueSelectOpponentMonster state resolveTarget action
                )
            )

    let returnOpponentMonsterToHand (state: GameState) : Result<ActionResolution, GameError> =
        awaitingOpponentMonsterInput state (fun targetId ->
            ActionResolution.Resolved [ ReturnedToHand targetId ])

    let destroyOpponentMonster (state: GameState) : Result<ActionResolution, GameError> =
        awaitingOpponentMonsterInput state (fun targetId -> ActionResolution.Resolved [ Destroyed targetId ])
