namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>
/// Trigger, continuous, and event-fold resolution. Depends on apply hooks from
/// <c>Game</c> to avoid a circular module dependency, and ties the knot between the event fold and
/// card activation: fast windows opened here run <c>CardActivation.activate</c>, which folds events
/// through this resolver.
/// </summary>
module internal EventResolver =

    type ApplyHooks = {
        ApplyEvent: GameState -> Event -> Result<GameState, DuelError>
        IsControlEvent: Event -> bool
        CheckLifePointGameOver: GameState -> Result<GameState, DuelError>
    }

    type private TriggerPassResult =
        | TriggerPaused of GameState
        | TriggerComplete of GameState
        | TriggerError of DuelError

    let private boardOf (state: GameState) =
        CardDataProjection.ofGameStateBoardFields state

    let private isBattleBeforeDamage (state: GameState) =
        match state.Phase with
        | BattlePhase (BattleStep.Damage (_, DamageTiming.BeforeDamageCalculation)) -> true
        | _ -> false

    let private collectFieldCardDataForPlayer (state: GameState) (player: PlayerId) : CardData list =
        let zones = (PlayerPair.get player state.Zones)

        [
            yield! zones.MonsterZones |> List.choose (Option.map (fun fieldMonster -> fieldMonster.Card))
            yield! zones.SpellTrapZones |> List.choose (Option.map (fun spellTrap -> spellTrap.Card))

            match zones.FieldZone with
            | Some fieldSpell -> yield fieldSpell.Card
            | None -> ()
        ]

    let private collectGraveyardCardDataForPlayer (state: GameState) (player: PlayerId) : CardData list =
        (PlayerPair.get player state.Zones).Graveyard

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
            match (PlayerPair.get player state.Zones).MonsterZones.[zoneIndex] with
            | Some { Position = FaceUpAttack | FaceUpDefense } -> true
            | _ -> false
        | Some (BoardQueries.OnField (player, FieldZone.SpellTrapZone zoneIndex)) ->
            match (PlayerPair.get player state.Zones).SpellTrapZones.[zoneIndex] with
            | Some { Position = FaceUp } -> true
            | _ -> false
        | Some (BoardQueries.OnField (player, FieldSpellZone)) ->
            match (PlayerPair.get player state.Zones).FieldZone with
            | Some { Position = FaceUp } -> true
            | _ -> false
        | _ -> false

    let private collectContinuousCards (state: GameState) : Card list =
        let playerTurn = state.PlayerTurn
        let opponent = DuelStateAccess.opponent playerTurn

        asCards state (
            collectFieldCardDataForPlayer state playerTurn
            @ collectFieldCardDataForPlayer state opponent
        )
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
        let rec resolveEvent (state: GameState) (event: Event) : Result<GameState, DuelError> =
            match event with
            | TurnEnded ->
                // Apply TurnEnded first (advance turn), then both-players no-chain triggers.
                hooks.ApplyEvent state TurnEnded
                |> Result.bind (fun stateAfterApply ->
                    match runTurnEndedTriggers stateAfterApply with
                    | TriggerPaused _ ->
                        failwith "TurnEnded trigger pass must not pause for input"
                    | TriggerError error -> Error error
                    | TriggerComplete stateAfterTriggers -> runContinuousEffects stateAfterTriggers)
            | _ when hooks.IsControlEvent event ->
                hooks.ApplyEvent state event
            | _ ->
                hooks.ApplyEvent state event
                |> Result.bind (fun stateAfterApply ->
                    match runTriggerEffects stateAfterApply event with
                    | TriggerPaused pausedState -> Ok pausedState
                    | TriggerError error -> Error error
                    | TriggerComplete stateAfterTriggers -> runContinuousEffects stateAfterTriggers)

        and foldResolvedEvents (state: GameState) (events: Events) : Result<GameState, DuelError> =
            events
            |> List.fold (fun stateResult event ->
                stateResult |> Result.bind (fun currentState -> resolveEvent currentState event)) (Ok state)

        and foldChainEvents (state: GameState) (events: Events) : Result<GameState, DuelError> =
            foldResolvedEvents state events
            |> Result.bind hooks.CheckLifePointGameOver

        and pauseOnAwaitingInput
            (sourceCardId: CardId)
            (state: GameState)
            (choices: Action list)
            (continueWith: Action -> Result<ActionResolution, DuelError>)
            (declareAsChainLink: bool)
            : GameState =
            // Owner override applies once, at the pause site. The continuation receives the
            // caller's state (possibly a determinized world) and must not re-inject a snapshot.
            let stateWithOwner = withEffectOwnerAnsweringPlayer state sourceCardId

            { stateWithOwner with
                PendingResolution =
                    Some (
                        CardInput (
                            sourceCardId,
                            choices,
                            fun supplied action ->
                                match continueWith action with
                                | Error error -> Error error
                                | Ok (ActionResolution.AwaitingInput (nestedChoices, nestedContinue)) ->
                                    Ok (
                                        pauseOnAwaitingInput
                                            sourceCardId
                                            supplied
                                            nestedChoices
                                            nestedContinue
                                            declareAsChainLink
                                    )
                                | Ok (ActionResolution.Resolvable resolve) ->
                                    let cleared = { supplied with PendingResolution = None }

                                    if declareAsChainLink then
                                        let registered =
                                            ChainController.registerActivation cleared sourceCardId resolve

                                        ChainController.afterChainLinkDeclared (chainHooks ()) registered
                                    else
                                        match resolve (boardOf cleared) with
                                        | [] -> Ok cleared
                                        | events -> foldResolvedEvents cleared events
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

        and processTurnEndedTriggerResolution
            (sourceCardId: CardId)
            (state: GameState)
            (resolution: ActionResolution)
            : TriggerPassResult option =
            match resolution with
            | ActionResolution.AwaitingInput _ ->
                Some (TriggerError (IllegalTurnEndedTrigger sourceCardId))
            | ActionResolution.Resolvable resolve ->
                match resolve (boardOf state) with
                | [] -> None
                | events ->
                    match foldResolvedEvents state events with
                    | Error error -> Some (TriggerError error)
                    | Ok stateAfterEvents ->
                        if stateAfterEvents.PendingResolution.IsSome
                           || not stateAfterEvents.Chain.IsEmpty then
                            Some (TriggerError (IllegalTurnEndedTrigger sourceCardId))
                        else
                            Some (TriggerComplete stateAfterEvents)

        and runTurnEndedTriggers (state: GameState) : TriggerPassResult =
            let cards = collectTriggerCards state

            let rec loop remaining currentState =
                match remaining with
                | [] -> TriggerComplete currentState
                | card :: rest when shouldSkipTriggerForCard currentState TurnEnded card ->
                    loop rest currentState
                | card :: rest ->
                    let resolution = invokeTrigger card currentState TurnEnded

                    match processTurnEndedTriggerResolution card.Data.id currentState resolution with
                    | None -> loop rest currentState
                    | Some (TriggerPaused _) ->
                        TriggerError (IllegalTurnEndedTrigger card.Data.id)
                    | Some (TriggerError error) -> TriggerError error
                    | Some (TriggerComplete stateAfterEvents) -> loop rest stateAfterEvents

            loop cards state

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
                    match foldResolvedEvents state events with
                    | Error error -> Some (TriggerError error)
                    | Ok stateAfterEvents ->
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
                    | Some (TriggerError error) -> TriggerError error
                    | Some (TriggerComplete stateAfterEvents) -> loop rest stateAfterEvents

            loop cards state

        and finishDeclaredChain (state: GameState) : Result<GameState, DuelError> =
            if state.Chain.IsEmpty then
                Ok state
            else
                match state.PendingResolution with
                | None
                | Some (FastActionWindow _) ->
                    ChainController.afterChainLinkDeclared (chainHooks ()) state
                | Some (CardInput _) -> Ok state

        and runTriggerEffects (state: GameState) (event: Event) : TriggerPassResult =
            match runTriggerEffectsForCards state event (collectTriggerCards state) with
            | TriggerPaused paused -> TriggerPaused paused
            | TriggerError error -> TriggerError error
            | TriggerComplete completed ->
                match event with
                | Activated _
                | FlipSummoned _ ->
                    match finishDeclaredChain completed with
                    | Ok stateAfterChain -> TriggerComplete stateAfterChain
                    | Error error -> TriggerError error
                | _ -> TriggerComplete completed

        and runContinuousEffects (state: GameState) : Result<GameState, DuelError> =
            collectContinuousCards state
            |> List.fold (fun stateResult card ->
                stateResult
                |> Result.bind (fun currentState ->
                    match card.Effects.continuousEffect (boardOf currentState) with
                    | ActionResolution.Resolvable resolve ->
                        match resolve (boardOf currentState) with
                        | [] -> Ok currentState
                        | events -> foldResolvedEvents currentState events
                    | ActionResolution.AwaitingInput _ -> Ok currentState)) (Ok state)

        and replayDeferredBattleFlip (state: GameState) (cardId: CardId) : Result<GameState * bool, DuelError> =
            match BoardQueries.findFieldMonsterByCardId (DuelStateAccess.boardOfGameState state) cardId with
            | None -> Ok (state, false)
            | Some (_, _, monster) ->
                let stateForEffect = withEffectOwnerAnsweringPlayer state cardId
                let card = CardDataProjection.requireCard state.Effects monster.Card
                let resolution = card.Effects.triggerEffect (boardOf stateForEffect) (Flipped cardId)

                match processTriggerResolution cardId (Flipped cardId) stateForEffect resolution with
                | None -> Ok (state, false)
                | Some (TriggerPaused pausedState) -> Ok (pausedState, true)
                | Some (TriggerComplete stateAfterEvents) -> Ok (stateAfterEvents, false)
                | Some (TriggerError error) -> Error error

        // Hooks are rebuilt per call (functions, not recursive values) so the knot needs no
        // recursive value bindings (warning 40) and no module-level mutable.
        and chainHooks () : ChainController.ChainHooks =
            { FoldEvents = foldChainEvents; Activate = activate }

        and activationHooks () : CardActivation.Hooks =
            {
                Chain = chainHooks ()
                Battle =
                    {
                        FoldEvents = foldChainEvents
                        ReplayDeferredBattleFlip = replayDeferredBattleFlip
                        CheckLifePointGameOver = hooks.CheckLifePointGameOver
                    }
            }

        and activate (cardId: CardId) (state: GameState) : Result<GameState, DuelError> =
            CardActivation.activate (activationHooks ()) cardId state

        resolveEvent, activationHooks ()

    type Resolver = {
        ResolveEvent: GameState -> Event -> Result<GameState, DuelError>
        /// <summary>Event fold, window control, activation, and battle hooks bound to this resolver.</summary>
        Activation: CardActivation.Hooks
    }

    let create (hooks: ApplyHooks) : Resolver =
        let resolveEvent, activation = withResolver hooks

        {
            ResolveEvent = resolveEvent
            Activation = activation
        }
