namespace YugiohBot.CardEffects

module internal TrapCards =

    open YugiohBot.Board

    open YugiohBot.Duel
    let private opponentOf = function
        | Player1 -> Player2
        | Player2 -> Player1

    let private setOnTurnAllowsActivation (state: GameState) (setOnTurn: int option) =
        match setOnTurn with
        | Some setTurn -> state.TurnNumber > setTurn
        | None -> false

    let private isExitBattleOpportunity (state: GameState) =
        match state.Phase, state.PendingResolution with
        | BattlePhase _, Some (FastActionWindow (_, _, Some _)) -> true
        | _ -> false

    let private battlePhaseBlocksActivation (state: GameState) =
        match state.Phase with
        | BattlePhase _ -> not (isExitBattleOpportunity state)
        | _ -> false

    let private faceDownSpellTrapFor
        (state: GameState)
        (player: PlayerId)
        (cardId: CardId)
        : FieldSpellTrap option =
        state.Zones.[player].SpellTrapZones
        |> List.tryPick (function
            | Some spellTrap when spellTrap.Card.id = cardId && spellTrap.Position = FaceDown ->
                Some spellTrap
            | _ -> None)

    let private canActivateTrap (card: Card) (state: GameState) =
        if battlePhaseBlocksActivation state then
            false
        else
            match GameQueries.findCardLocationFromGameState state card.id with
            | InHand _ -> false
            | OnField (player, FieldZone.SpellTrapZone _) ->
                match faceDownSpellTrapFor state player card.id with
                | None -> false
                | Some spellTrap when not (setOnTurnAllowsActivation state spellTrap.SetOnTurn) ->
                    false
                | Some _ ->
                    match state.PendingResolution with
                    | Some (FastActionWindow _) ->
                        player = state.AnsweringPlayer
                    | Some (CardInput _) -> false
                    | None ->
                        GameQueries.isMainPhaseFromGameState state
                        && state.Chain.IsEmpty
                        && player = state.PlayerTurn
                        && player = state.AnsweringPlayer
            | _ -> false

    let private canSetTrap (card: Card) (state: GameState) =
        if not (GameQueries.isMainPhaseFromGameState state) then
            false
        else
            match GameQueries.findCardLocationFromGameState state card.id with
            | InHand player when player = GameQueries.playerTurnFromGameState state ->
                GameQueries.emptySpellTrapZoneIndices (GameQueries.playerTurnZonesFromGameState state)
                |> List.isEmpty
                |> not
            | _ -> false

    let defaultTriggerEffect (_state: GameState) (_event: GameEvent) (_card: Card) : ActionResolution =
        ActionResolution.Resolvable (fun _ -> [])

    let noContinuousEffect (_state: GameState) (_card: Card) : ActionResolution =
        ActionResolution.Resolvable (fun _ -> [])

    let normalTrapCard
        (name: string)
        (triggerEffect: GameState -> GameEvent -> Card -> ActionResolution)
        (continuousEffect: GameState -> Card -> ActionResolution)
        : Card =
        CardSelfRef.build (fun self ->
            {
                id = System.Guid.NewGuid()
                info = CardInfo.Trap (name, TrapType.Normal)
                canNormalSummon = fun _ -> false
                canSet = fun state -> canSetTrap (self ()) state
                canAttack = fun _ -> false
                canActivate = fun state -> canActivateTrap (self ()) state
                canSpecialSummon = fun _ -> false
                specialSummonTributes = fun _ -> []
                triggerEffect = fun state event -> triggerEffect state event (self ())
                continuousEffect = fun state -> continuousEffect state (self ())
            }
        )

    let controllerOf (state: GameState) (cardId: CardId) : PlayerId option =
        match GameQueries.findCardLocationFromGameState state cardId with
        | OnField (player, _) -> Some player
        | InGraveyard player -> Some player
        | InHand player -> Some player
        | InDeck player -> Some player
        | NotFound -> None

    let opponentMonsterCount (state: GameState) (controller: PlayerId) : int =
        state.Zones.[opponentOf controller].MonsterZones
        |> List.choose id
        |> List.length
