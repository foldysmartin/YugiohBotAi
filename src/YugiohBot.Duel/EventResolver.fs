namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>
/// Trigger, continuous, and event-fold resolution. Depends on apply hooks from
/// <c>Game</c> to avoid a circular module dependency.
/// </summary>
module internal EventResolver =

    type ApplyHooks = {
        ApplyEvent: GameState -> Event -> GameState
        IsControlEvent: Event -> bool
        CheckLifePointGameOver: GameState -> GameState
    }

    type private TriggerPassResult =
        | TriggerPaused of GameState
        | TriggerComplete of GameState

    let private boardOf (state: GameState) =
        CardDataProjection.ofGameStateBoardFields state

    let private isBattleBeforeDamage (state: GameState) =
        match state.Phase with
        | BattlePhase (BattleStep.Damage (_, DamageTiming.BeforeDamageCalculation)) -> true
        | _ -> false

    let private collectFieldCardDataForPlayer (state: GameState) (player: PlayerId) : CardData list =
        let zones = state.Zones.[player]

        [
            yield! zones.MonsterZones |> List.choose (Option.map (fun fieldMonster -> fieldMonster.Card))
            yield! zones.SpellTrapZones |> List.choose (Option.map (fun spellTrap -> spellTrap.Card))

            match zones.FieldZone with
            | Some fieldSpell -> yield fieldSpell.Card
            | None -> ()
        ]

    let private collectGraveyardCardDataForPlayer (state: GameState) (player: PlayerId) : CardData list =
        state.Zones.[player].Graveyard

    let private asCards (state: GameState) (data: CardData list) : Card list =
        data |> List.map (CardDataProjection.requireCard state.Effects)

    let private collectTriggerCards (state: GameState) : Card list =
        let playerTurn = state.PlayerTurn
        let opponent = DuelStateAccess.opponent playerTurn

        asCards state (
            collectFieldCardDataForPlayer state playerTurn
            @ collectFieldCardDataForPlayer state opponent
            @ collectGraveyardCardDataForPlayer state playerTurn
            @ collectGraveyardCardDataForPlayer state opponent
        )

    let private shouldInvokeContinuousEffect (state: GameState) (card: Card) =
        match BoardQueries.findCardLocation (DuelStateAccess.boardOfGameState state) card.Data.id with
        | Some (BoardQueries.OnField (player, FieldZone.MonsterZone zoneIndex)) ->
            match state.Zones.[player].MonsterZones.[zoneIndex] with
            | Some { Position = FaceUpAttack | FaceUpDefense } -> true
            | _ -> false
        | Some (BoardQueries.OnField (player, FieldZone.SpellTrapZone zoneIndex)) ->
            match state.Zones.[player].SpellTrapZones.[zoneIndex] with
            | Some { Position = FaceUp } -> true
            | _ -> false
        | Some (BoardQueries.OnField (player, FieldSpellZone)) ->
            match state.Zones.[player].FieldZone with
            | Some { Position = FaceUp } -> true
            | _ -> false
        | _ -> true

    let private collectContinuousCards (state: GameState) : Card list =
        collectTriggerCards state
        |> List.filter (fun card -> shouldInvokeContinuousEffect state card)

    let private shouldSkipTriggerForCard (state: GameState) (event: Event) (card: Card) =
        match event with
        | Flipped subjectId when isBattleBeforeDamage state && card.Data.id = subjectId -> true
        | _ -> false

    let private withEffectOwnerAnsweringPlayer (state: GameState) (cardId: CardId) : GameState =
        match BoardQueries.findCardLocation (DuelStateAccess.boardOfGameState state) cardId with
        | Some (BoardQueries.OnField (owner, FieldZone.MonsterZone _)) when owner <> state.PlayerTurn ->
            { state with AnsweringPlayer = owner }
        | _ -> state

    let private invokeTrigger (card: Card) (state: GameState) (event: Event) : ActionResolution =
        card.Effects.triggerEffect (boardOf state) event

    let private withResolver (hooks: ApplyHooks) =
        let rec resolveEvent (state: GameState) (event: Event) : GameState =
            match event with
            | TurnEnded ->
                // Triggers see the ending PlayerTurn; Board.apply then advances turn.
                match runTriggerEffects state TurnEnded with
                | TriggerPaused pausedState -> pausedState
                | TriggerComplete stateAfterTriggers ->
                    hooks.ApplyEvent stateAfterTriggers TurnEnded
                    |> runContinuousEffects
            | _ when hooks.IsControlEvent event ->
                hooks.ApplyEvent state event
            | _ ->
                let stateAfterApply = hooks.ApplyEvent state event

                match runTriggerEffects stateAfterApply event with
                | TriggerPaused pausedState -> pausedState
                | TriggerComplete stateAfterTriggers -> runContinuousEffects stateAfterTriggers

        and foldResolvedEvents (state: GameState) (events: Events) : GameState =
            List.fold resolveEvent state events

        and foldChainEvents (state: GameState) (events: Events) : GameState =
            foldResolvedEvents state events
            |> hooks.CheckLifePointGameOver

        and pauseOnAwaitingInput
            (sourceCardId: CardId)
            (state: GameState)
            (choices: Action list)
            (continueWith: Action -> Result<ActionResolution, DuelError>)
            (declareAsChainLink: bool)
            : GameState =
            let stateWithOwner = withEffectOwnerAnsweringPlayer state sourceCardId

            { stateWithOwner with
                PendingResolution =
                    Some (
                        CardInput (
                            sourceCardId,
                            choices,
                            fun action ->
                                match continueWith action with
                                | Error e -> Error e
                                | Ok (ActionResolution.AwaitingInput (nestedChoices, nestedContinue)) ->
                                    Ok (
                                        pauseOnAwaitingInput
                                            sourceCardId
                                            stateWithOwner
                                            nestedChoices
                                            nestedContinue
                                            declareAsChainLink
                                    )
                                | Ok (ActionResolution.Resolvable resolve) ->
                                    let cleared = { stateWithOwner with PendingResolution = None }

                                    if declareAsChainLink then
                                        let registered =
                                            ChainController.registerActivation cleared sourceCardId resolve

                                        Ok (ChainController.afterChainLinkDeclared foldChainEvents registered)
                                    else
                                        match resolve (boardOf cleared) with
                                        | [] -> Ok cleared
                                        | events -> Ok (foldResolvedEvents cleared events)
                        )
                    ) }

        and isActivatedSubject (event: Event) (cardId: CardId) =
            match event with
            | Activated (activatedId, _, _) when activatedId = cardId -> true
            | _ -> false

        and isFlipSummonedSubject (event: Event) (cardId: CardId) =
            match event with
            | FlipSummoned flipSummonedId when flipSummonedId = cardId -> true
            | _ -> false

        and processTriggerResolution
            (sourceCardId: CardId)
            (event: Event)
            (state: GameState)
            (resolution: ActionResolution)
            : TriggerPassResult option =
            match resolution with
            | ActionResolution.Resolvable resolve when isActivatedSubject event sourceCardId ->
                let stateWithLink = ChainController.registerActivation state sourceCardId resolve
                Some (TriggerComplete stateWithLink)
            | ActionResolution.Resolvable resolve when isFlipSummonedSubject event sourceCardId ->
                match resolve (boardOf state) with
                | [] -> None
                | _ ->
                    let stateWithLink =
                        ChainController.registerActivation state sourceCardId resolve

                    Some (TriggerComplete stateWithLink)
            | ActionResolution.Resolvable resolve ->
                match resolve (boardOf state) with
                | [] -> None
                | events ->
                    let stateAfterEvents = foldResolvedEvents state events

                    if stateAfterEvents.PendingResolution.IsSome then
                        Some (TriggerPaused stateAfterEvents)
                    else
                        Some (TriggerComplete stateAfterEvents)
            | ActionResolution.AwaitingInput (choices, continueWith) ->
                Some (
                    TriggerPaused (
                        pauseOnAwaitingInput
                            sourceCardId
                            state
                            choices
                            continueWith
                            (isFlipSummonedSubject event sourceCardId
                             || isActivatedSubject event sourceCardId)
                    )
                )

        and runTriggerEffectsForCards (state: GameState) (event: Event) (cards: Card list) : TriggerPassResult =
            let rec loop remaining currentState =
                match remaining with
                | [] -> TriggerComplete currentState
                | card :: rest when shouldSkipTriggerForCard currentState event card ->
                    loop rest currentState
                | card :: rest ->
                    let resolution = invokeTrigger card currentState event

                    match processTriggerResolution card.Data.id event currentState resolution with
                    | None -> loop rest currentState
                    | Some (TriggerPaused pausedState) -> TriggerPaused pausedState
                    | Some (TriggerComplete stateAfterEvents) -> loop rest stateAfterEvents

            loop cards state

        and finishDeclaredChain (state: GameState) : GameState =
            if state.Chain.IsEmpty then
                state
            else
                match state.PendingResolution with
                | None
                | Some (FastActionWindow _) ->
                    ChainController.afterChainLinkDeclared foldChainEvents state
                | Some (CardInput _) -> state

        and runTriggerEffects (state: GameState) (event: Event) : TriggerPassResult =
            match runTriggerEffectsForCards state event (collectTriggerCards state) with
            | TriggerPaused paused -> TriggerPaused paused
            | TriggerComplete completed ->
                match event with
                | Activated _
                | FlipSummoned _ -> TriggerComplete (finishDeclaredChain completed)
                | _ -> TriggerComplete completed

        and runContinuousEffects (state: GameState) : GameState =
            collectContinuousCards state
            |> List.fold (fun currentState card ->
                match card.Effects.continuousEffect (boardOf currentState) with
                | ActionResolution.Resolvable resolve ->
                    match resolve (boardOf currentState) with
                    | [] -> currentState
                    | events -> foldResolvedEvents currentState events
                | ActionResolution.AwaitingInput _ -> currentState) state

        let foldEvents (state: GameState) (events: Events) : GameState =
            events
            |> List.fold resolveEvent state
            |> hooks.CheckLifePointGameOver

        let replayDeferredBattleFlip (state: GameState) (cardId: CardId) : GameState * bool =
            match BoardQueries.findFieldMonsterByCardId (DuelStateAccess.boardOfGameState state) cardId with
            | None -> state, false
            | Some (_, _, monster) ->
                let stateForEffect = withEffectOwnerAnsweringPlayer state cardId
                let card = CardDataProjection.requireCard state.Effects monster.Card
                let resolution = card.Effects.triggerEffect (boardOf stateForEffect) (Flipped cardId)

                match processTriggerResolution cardId (Flipped cardId) stateForEffect resolution with
                | None -> state, false
                | Some (TriggerPaused pausedState) -> pausedState, true
                | Some (TriggerComplete stateAfterEvents) -> stateAfterEvents, false

        resolveEvent, foldEvents, replayDeferredBattleFlip

    type Resolver = {
        ResolveEvent: GameState -> Event -> GameState
        FoldEvents: GameState -> Events -> GameState
        ReplayDeferredBattleFlip: GameState -> CardId -> GameState * bool
    }

    let create (hooks: ApplyHooks) : Resolver =
        let resolveEvent, foldEvents, replayDeferredBattleFlip = withResolver hooks

        {
            ResolveEvent = resolveEvent
            FoldEvents = foldEvents
            ReplayDeferredBattleFlip = replayDeferredBattleFlip
        }
