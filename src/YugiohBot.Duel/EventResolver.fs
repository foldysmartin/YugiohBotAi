namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>
/// Trigger, continuous, and event-fold resolution. Depends on apply hooks from
/// <c>Game</c> to avoid a circular module dependency.
/// </summary>
module internal EventResolver =

    type ApplyHooks = {
        ApplyEvent: GameState -> GameEvent -> GameState
        IsControlEvent: GameEvent -> bool
        CheckLifePointGameOver: GameState -> GameState
    }

    type private TriggerPassResult =
        | TriggerPaused of GameState
        | TriggerComplete of GameState

    let private isBattleBeforeDamage (state: GameState) =
        match state.Phase with
        | BattlePhase (BattleStep.Damage (_, DamageTiming.BeforeDamageCalculation)) -> true
        | _ -> false

    let private collectFieldCardsForPlayer (state: GameState) (player: PlayerId) : Card list =
        let zones = state.Zones.[player]

        [
            yield! zones.MonsterZones |> List.choose (Option.map (fun fieldMonster -> fieldMonster.Card))
            yield! zones.SpellTrapZones |> List.choose (Option.map (fun spellTrap -> spellTrap.Card))

            match zones.FieldZone with
            | Some fieldSpell -> yield fieldSpell.Card
            | None -> ()
        ]

    let private collectGraveyardCardsForPlayer (state: GameState) (player: PlayerId) : Card list =
        state.Zones.[player].Graveyard

    let private collectTriggerCards (state: GameState) : Card list =
        let playerTurn = state.PlayerTurn
        let opponent = GameQueriesImpl.opponent playerTurn

        collectFieldCardsForPlayer state playerTurn
        @ collectFieldCardsForPlayer state opponent
        @ collectGraveyardCardsForPlayer state playerTurn
        @ collectGraveyardCardsForPlayer state opponent

    let private shouldInvokeContinuousEffect (state: GameState) (card: Card) =
        match GameQueriesImpl.findCardLocationFromGameState state card.id with
        | OnField (player, FieldZone.MonsterZone zoneIndex) ->
            match state.Zones.[player].MonsterZones.[zoneIndex] with
            | Some { Position = FaceUpAttack | FaceUpDefense } -> true
            | _ -> false
        | OnField (player, FieldZone.SpellTrapZone zoneIndex) ->
            match state.Zones.[player].SpellTrapZones.[zoneIndex] with
            | Some { Position = FaceUp } -> true
            | _ -> false
        | OnField (player, FieldSpellZone) ->
            match state.Zones.[player].FieldZone with
            | Some { Position = FaceUp } -> true
            | _ -> false
        | _ -> true

    let private collectContinuousCards (state: GameState) : Card list =
        collectTriggerCards state
        |> List.filter (fun card -> shouldInvokeContinuousEffect state card)

    let private shouldSkipTriggerForCard (state: GameState) (event: GameEvent) (card: Card) =
        match event with
        | Flipped subjectId when isBattleBeforeDamage state && card.id = subjectId -> true
        | _ -> false

    let private withEffectOwnerAnsweringPlayer (state: GameState) (cardId: CardId) : GameState =
        match GameQueriesImpl.findCardLocationFromGameState state cardId with
        | OnField (owner, FieldZone.MonsterZone _) when owner <> state.PlayerTurn ->
            { state with AnsweringPlayer = owner }
        | _ -> state

    let private invokeTrigger (card: Card) (state: GameState) (event: GameEvent) : ActionResolution =
        card.triggerEffect state event

    let private withResolver (hooks: ApplyHooks) =
        let rec resolveEvent (state: GameState) (event: GameEvent) : GameState =
            if hooks.IsControlEvent event then
                hooks.ApplyEvent state event
            else
                let stateAfterApply = hooks.ApplyEvent state event

                match runTriggerEffects stateAfterApply event with
                | TriggerPaused pausedState -> pausedState
                | TriggerComplete stateAfterTriggers -> runContinuousEffects stateAfterTriggers

        and foldResolvedEvents (state: GameState) (events: Events) : GameState =
            List.fold resolveEvent state events

        and pauseOnAwaitingInput
            (sourceCardId: CardId)
            (state: GameState)
            (choices: GameAction list)
            (continueWith: GameAction -> Result<ActionResolution, GameError>)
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

                                        Ok (ChainController.afterChainLinkDeclared registered)
                                    else
                                        match resolve cleared with
                                        | [] -> Ok cleared
                                        | events -> Ok (foldResolvedEvents cleared events)
                        )
                    ) }

        and isActivatedSubject (event: GameEvent) (cardId: CardId) =
            match event with
            | Activated activatedId when activatedId = cardId -> true
            | _ -> false

        and isFlipSummonedSubject (event: GameEvent) (cardId: CardId) =
            match event with
            | FlipSummoned flipSummonedId when flipSummonedId = cardId -> true
            | _ -> false

        and processTriggerResolution
            (sourceCardId: CardId)
            (event: GameEvent)
            (state: GameState)
            (resolution: ActionResolution)
            : TriggerPassResult option =
            match resolution with
            | ActionResolution.Resolvable resolve when isActivatedSubject event sourceCardId ->
                let stateWithLink = ChainController.registerActivation state sourceCardId resolve
                Some (TriggerComplete stateWithLink)
            | ActionResolution.Resolvable resolve when isFlipSummonedSubject event sourceCardId ->
                match resolve state with
                | [] -> None
                | _ ->
                    let stateWithLink =
                        ChainController.registerActivation state sourceCardId resolve

                    Some (TriggerComplete stateWithLink)
            | ActionResolution.Resolvable resolve ->
                match resolve state with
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

        and runTriggerEffectsForCards (state: GameState) (event: GameEvent) (cards: Card list) : TriggerPassResult =
            let rec loop remaining currentState =
                match remaining with
                | [] -> TriggerComplete currentState
                | card :: rest when shouldSkipTriggerForCard currentState event card ->
                    loop rest currentState
                | card :: rest ->
                    let resolution = invokeTrigger card currentState event

                    match processTriggerResolution card.id event currentState resolution with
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
                    ChainController.afterChainLinkDeclared state
                | Some (CardInput _) -> state

        and runTriggerEffects (state: GameState) (event: GameEvent) : TriggerPassResult =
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
                match card.continuousEffect currentState with
                | ActionResolution.Resolvable resolve ->
                    match resolve currentState with
                    | [] -> currentState
                    | events -> foldResolvedEvents currentState events
                | ActionResolution.AwaitingInput _ -> currentState) state

        let foldEvents (state: GameState) (events: Events) : GameState =
            events
            |> List.fold resolveEvent state
            |> hooks.CheckLifePointGameOver

        let replayDeferredBattleFlip (state: GameState) (cardId: CardId) : GameState * bool =
            match GameQueriesImpl.findFieldMonsterByCardIdFromGameState state cardId with
            | None -> state, false
            | Some (_, _, monster) ->
                let stateForEffect = withEffectOwnerAnsweringPlayer state cardId
                let resolution = monster.Card.triggerEffect stateForEffect (Flipped cardId)

                match processTriggerResolution cardId (Flipped cardId) stateForEffect resolution with
                | None -> state, false
                | Some (TriggerPaused pausedState) -> pausedState, true
                | Some (TriggerComplete stateAfterEvents) -> stateAfterEvents, false

        resolveEvent, foldEvents, replayDeferredBattleFlip

    type Resolver = {
        ResolveEvent: GameState -> GameEvent -> GameState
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
