namespace YugiohBot.Duel

module internal Game =

    open YugiohBot.Board

    open YugiohBot.Duel
    open YugiohBot.Shuffle

    let private openingHandSize = 5
    let private startingLifePoints = 8000
    let private monsterZoneCount = 5
    let private spellTrapZoneCount = 5
    let private emptyMonsterZones = List.init monsterZoneCount (fun _ -> None)
    let private emptySpellTrapZones = List.init spellTrapZoneCount (fun _ -> None)
    let private initialLifePoints =
        Map.ofList [ Player1, startingLifePoints; Player2, startingLifePoints ]

    let private opponentOf = GameQueriesImpl.opponent

    type private AfterIdle =
        | RemainIdle
        | OpenOpportunityWindow

    let private shouldSkipDraw (state: GameState) =
        state.TurnNumber = 1

    let private applyBoardEvents (state: GameState) (events: Events) : GameState =
        CardDataProjection.applyBoardEvents state events

    let private advanceToMainPhase1 (state: GameState) : GameState =
        if state.GameOver.IsSome then
            state
        elif shouldSkipDraw state then
            applyBoardEvents state [ PhaseChanged MainPhase1 ]
        else
            applyBoardEvents state [ Drawn (state.ActivePlayer, 1); PhaseChanged MainPhase1 ]

    let private isValidZoneIndex zoneIndex =
        zoneIndex >= 0 && zoneIndex < monsterZoneCount

    let private getPlayerTurnZones (state: GameState) =
        GameQueriesImpl.playerTurnZones state

    let private findCardOnField (state: GameState) (cardId: CardId) : Card option =
        match GameQueriesImpl.findCardLocation state cardId with
        | OnField (player, FieldZone.MonsterZone zoneIndex) ->
            state.Zones.[player].MonsterZones.[zoneIndex] |> Option.map (fun monster -> monster.Card)
        | OnField (player, FieldZone.SpellTrapZone zoneIndex) ->
            state.Zones.[player].SpellTrapZones.[zoneIndex] |> Option.map (fun spellTrap -> spellTrap.Card)
        | OnField (player, FieldSpellZone) ->
            state.Zones.[player].FieldZone |> Option.map (fun fieldSpell -> fieldSpell.Card)
        | _ -> None

    let private opponentHasMonsters (state: GameState) =
        let opponent = opponentOf state.PlayerTurn
        state.Zones.[opponent].MonsterZones |> List.exists Option.isSome

    let internal checkLifePointGameOver (state: GameState) : GameState =
        state.LifePoints
        |> Map.toList
        |> List.tryFind (fun (_, lifePoints) -> lifePoints <= 0)
        |> function
            | None -> state
            | Some (loser, _) ->
                let winner = opponentOf loser
                applyBoardEvents state [ GameOver (winner, LifePointsDepleted loser) ]

    // Event order matters for battle resolution: DeclaredAttack must precede destruction / LifePointsLost
    // from the same attack so flip-and-calc uses the updated defender position.
    let private isValidSpellTrapZoneIndex zoneIndex =
        zoneIndex >= 0 && zoneIndex < spellTrapZoneCount

    let private emptySpellTrapZoneIndices (zones: PlayerZones) =
        GameQueriesImpl.emptySpellTrapZoneIndices zones

    let private spellTypeOf (card: Card) =
        match card.info with
        | CardInfo.Spell (_, spellType) -> Some spellType
        | _ -> None

    let isControlEvent = function
        | PhaseChanged _ | GameOver _ -> true
        | _ -> false

    let internal applyEvent (state: GameState) (event: GameEvent) : GameState =
        applyBoardEvents state [ event ]

    let private eventResolver =
        EventResolver.create {
            ApplyEvent = applyEvent
            IsControlEvent = isControlEvent
            CheckLifePointGameOver = checkLifePointGameOver
        }

    let private foldEvents (state: GameState) (events: Events) : GameState =
        eventResolver.FoldEvents state events


    let private destroyOwnFieldZoneOccupant (state: GameState) : GameState =
        let player = state.PlayerTurn

        match state.Zones.[player].FieldZone with
        | None -> state
        | Some { Card = card } -> foldEvents state [ Destroyed card.id ]

    let private destroyOpponentFaceUpFieldSpell (state: GameState) : GameState =
        let opponent = opponentOf state.PlayerTurn

        match state.Zones.[opponent].FieldZone with
        | Some { Position = FaceUp; Card = card } -> foldEvents state [ Destroyed card.id ]
        | _ -> state

    let private resolveSetNormalSpellTrap (cardId: CardId) (emptyZoneIndices: int list) : Result<ActionResolution, GameError> =
        ZoneSelection.resolveEmptyZones
            emptyZoneIndices
            NoEmptySpellTrapZone
            Target.SpellTrapZone
            (fun zoneIndex -> [ SpellTrapSet (cardId, zoneIndex, FaceDown) ])

    let private resolveActivateFromHandIntoSpellTrapZone (cardId: CardId) (emptyZoneIndices: int list) : Result<ActionResolution, GameError> =
        ZoneSelection.resolveEmptyZones
            emptyZoneIndices
            NoEmptySpellTrapZone
            Target.SpellTrapZone
            (fun zoneIndex -> [
                SpellTrapSet (cardId, zoneIndex, FaceUp)
                Activated cardId
            ])

    let private fieldSpellReplacementDestroyEvents (state: GameState) : GameEvent list =
        let player = state.PlayerTurn
        let opponent = opponentOf player

        [
            match state.Zones.[player].FieldZone with
            | Some { Card = card } -> yield Destroyed card.id
            | None -> ()

            match state.Zones.[opponent].FieldZone with
            | Some { Position = FaceUp; Card = card } -> yield Destroyed card.id
            | _ -> ()
        ]

    let private resolveActivateFieldSpellFromHand (state: GameState) (cardId: CardId) : Result<ActionResolution, GameError> =
        Ok (
            ActionResolution.Resolvable (fun _ -> (
                fieldSpellReplacementDestroyEvents state
                @ [ FieldSpellSet (cardId, FaceUp); Activated cardId ]
            ))
        )

    let private activateFromFieldEvents (state: GameState) (card: Card) (player: PlayerId) (zone: FieldZone) : Result<Events, GameError> =
        if player <> state.ActivePlayer then
            Error (CardNotOnField card.id)
        else
            match zone with
            | FieldZone.SpellTrapZone zoneIndex ->
                match state.Zones.[player].SpellTrapZones.[zoneIndex] with
                | None -> Error (CardNotOnField card.id)
                | Some { Position = FaceUp } -> Error (CardAlreadyFaceUp card.id)
                | Some { Position = FaceDown } -> Ok [ Activated card.id ]
            | FieldSpellZone ->
                match state.Zones.[player].FieldZone with
                | None -> Error (CardNotOnField card.id)
                | Some { Position = FaceUp } -> Error (CardAlreadyFaceUp card.id)
                | Some { Position = FaceDown } ->
                    let opponent = opponentOf player

                    let destroyEvents =
                        match state.Zones.[opponent].FieldZone with
                        | Some { Position = FaceUp; Card = oppCard } -> [ Destroyed oppCard.id ]
                        | _ -> []

                    Ok (destroyEvents @ [ Activated card.id ])
            | FieldZone.MonsterZone _ -> Error (CardNotOnField card.id)

    let private aggregateMainPhaseActions (state: GameState) : GameAction list =
        let zones = getPlayerTurnZones state

        let fromHand =
            zones.Hand
            |> List.collect (fun card ->
                [
                    if card.canNormalSummon state then NormalSummon card.id
                    if card.canSet state then GameAction.Set card.id
                    if card.canActivate state then Activate card.id
                    if card.canSpecialSummon state then SpecialSummon card.id
                ])

        let fromSpellTrapField =
            zones.SpellTrapZones
            |> List.choose id
            |> List.collect (fun spellTrap ->
                let card = spellTrap.Card

                [
                    if spellTrap.Position = FaceDown && card.canActivate state then Activate card.id
                ])

        let fromFieldZone =
            zones.FieldZone
            |> Option.toList
            |> List.collect (fun fieldSpell ->
                let card = fieldSpell.Card

                [
                    if fieldSpell.Position = FaceDown && card.canActivate state then Activate card.id
                ])

        let fromField =
            zones.MonsterZones
            |> List.choose id
            |> List.collect (fun fieldMonster ->
                let card = fieldMonster.Card

                [
                    if PositionEligibility.canFlipSummon state card.id then FlipSummon card.id
                    if PositionEligibility.canChangePosition state card.id then ChangePosition card.id
                ])

        fromHand @ fromField @ fromSpellTrapField @ fromFieldZone

    let private enumerateAttackTargets (state: GameState) (card: Card) : GameAction list =
        if not (card.canAttack state) then
            []
        else
            let opponent = opponentOf state.PlayerTurn
            let opponentZones = state.Zones.[opponent]

            let opponentMonsters =
                opponentZones.MonsterZones
                |> List.choose id
                |> List.map (fun monster -> monster.Card.id)

            let monsterTargets =
                opponentMonsters
                |> List.map (fun defenderCardId ->
                    Attack (card.id, AttackTarget.Monster defenderCardId))

            let directTarget =
                if List.isEmpty opponentMonsters then
                    [ Attack (card.id, Direct) ]
                else
                    []

            monsterTargets @ directTarget

    let private aggregateBattlePhaseActions (state: GameState) : GameAction list =
        let zones = getPlayerTurnZones state

        zones.MonsterZones
        |> List.choose id
        |> List.collect (fun fieldMonster ->
            enumerateAttackTargets state fieldMonster.Card)

    let private battleHooks: BattlePipeline.Hooks = {
        FoldEvents = foldEvents
        ReplayDeferredBattleFlip = eventResolver.ReplayDeferredBattleFlip
        CheckLifePointGameOver = checkLifePointGameOver
    }

    let private runDamageTimingPipeline state attackerId target timing =
        BattlePipeline.runDamageTimingPipeline battleHooks state attackerId target timing

    let private tryResumeBattleDamage state =
        BattlePipeline.tryResumeBattleDamage battleHooks state

    let private findDefender state defenderCardId =
        BattlePipeline.findDefender state defenderCardId

    let rec private handleCardApplyResult
        (sourceCardId: CardId)
        (state: GameState)
        (afterIdle: AfterIdle)
        (result: Result<ActionResolution, GameError>)
        : Result<GameState, GameError> =
        result
        |> Result.map (function
            | ActionResolution.AwaitingInput (choices, continueWith) ->
                { state with
                    PendingResolution =
                        Some (
                            CardInput (
                                sourceCardId,
                                choices,
                                fun action ->
                                    continueWith action
                                    |> handleCardApplyResult sourceCardId state afterIdle
                            )
                        ) }
            | ActionResolution.Resolvable resolve ->
                let stateAfterContinue =
                    match state.PendingResolution with
                    | Some (FastActionWindow _) -> state
                    | Some (CardInput _)
                    | None -> { state with PendingResolution = None }

                if ChainController.isFaceUpSpellOrTrap stateAfterContinue sourceCardId then
                    let cleared = { stateAfterContinue with PendingResolution = None }

                    let registered =
                        ChainController.registerActivation cleared sourceCardId resolve

                    let afterDeclare = ChainController.afterChainLinkDeclared registered

                    match tryResumeBattleDamage afterDeclare with
                    | stateAfter when stateAfter.PendingResolution.IsSome -> stateAfter
                    | stateAfter -> stateAfter
                else
                    let events = resolve stateAfterContinue

                    match foldEvents stateAfterContinue events |> tryResumeBattleDamage with
                    | stateAfterEvents when stateAfterEvents.PendingResolution.IsSome -> stateAfterEvents
                    | stateAfterEvents ->
                        let idle = { stateAfterEvents with PendingResolution = None }

                        match afterIdle with
                        | OpenOpportunityWindow when idle.Chain.IsEmpty && idle.GameOver.IsNone ->
                            ChainController.openOpportunityWindow idle None
                        | OpenOpportunityWindow
                        | RemainIdle -> idle)

    let private resolveAttack
        (state: GameState)
        (attackerCardId: CardId)
        (target: AttackTarget)
        : Result<GameState, GameError> =
        if state.Phase <> BattlePhase BattleStep.Battle then
            Error (ActionNotAvailable (Attack (attackerCardId, target)))
        else
            match GameQueriesImpl.findFieldMonsterByCardId state attackerCardId with
            | None -> Error (CardNotOnField attackerCardId)
            | Some (player, _, attacker) when player <> state.PlayerTurn ->
                Error (CardNotOnField attackerCardId)
            | Some (_, _, attacker) ->
                if attacker.Position <> FaceUpAttack then
                    Error (AttackerNotInAttackPosition attackerCardId)
                elif attacker.AttackedOnTurn = Some state.TurnNumber then
                    Error (MonsterAlreadyAttacked attackerCardId)
                elif not (attacker.Card.canAttack state) then
                    Error (ActionNotAvailable (Attack (attackerCardId, target)))
                else
                    match target with
                    | Direct when opponentHasMonsters state -> Error DirectAttackNotAllowed
                    | AttackTarget.Monster defenderCardId ->
                        match findDefender state defenderCardId with
                        | Error e -> Error e
                        | Ok _ -> Ok (runDamageTimingPipeline state attacker.Card.id target DamageTiming.Start)
                    | Direct -> Ok (runDamageTimingPipeline state attacker.Card.id target DamageTiming.Start)

    let createGame (rng: System.Random) (firstPlayer: PlayerId) (player1Deck: Card list) (player2Deck: Card list) : Result<GameState, SetupError> =
        let validateDeck playerId deck =
            let count = List.length deck
            if count < openingHandSize then
                Error (DeckTooSmall (playerId, openingHandSize, count))
            else
                Ok deck

        match validateDeck Player1 player1Deck with
        | Error e -> Error e
        | Ok _ ->
            match validateDeck Player2 player2Deck with
            | Error e -> Error e
            | Ok _ ->
                let p1Shuffled = Shuffle.shuffle rng (player1Deck |> List.map id)
                let p2Shuffled = Shuffle.shuffle rng (player2Deck |> List.map id)
                let p1Hand, p1Rest = List.splitAt openingHandSize p1Shuffled
                let p2Hand, p2Rest = List.splitAt openingHandSize p2Shuffled

                let initialState = {
                    PlayerTurn = firstPlayer
                    ActivePlayer = firstPlayer
                    TurnNumber = 1
                    Phase = DrawPhase
                    Zones =
                        Map.ofList [
                            Player1,
                                { Deck = p1Rest
                                  Hand = p1Hand
                                  MonsterZones = emptyMonsterZones
                                  SpellTrapZones = emptySpellTrapZones
                                  FieldZone = None
                                  Graveyard = []
                                  NormalSummonOnTurn = None }
                            Player2,
                                { Deck = p2Rest
                                  Hand = p2Hand
                                  MonsterZones = emptyMonsterZones
                                  SpellTrapZones = emptySpellTrapZones
                                  FieldZone = None
                                  Graveyard = []
                                  NormalSummonOnTurn = None }
                        ]
                    LifePoints = initialLifePoints
                    GameOver = None
                    PendingResolution = None
                    Chain = Chain.Empty
                    AdditionalVisibility = []
                }

                Ok (advanceToMainPhase1 initialState)

    let private canPerformMainPhaseAction (state: GameState) =
        GameQueriesImpl.isMainPhase state

    let private mainPhaseActions (state: GameState) : GameAction list =
        aggregateMainPhaseActions state

    let private mainPhase1TransitionActions (state: GameState) : GameAction list =
        if state.TurnNumber = 1 then
            [ ChangePhase EndPhase ]
        else
            [ ChangePhase (BattlePhase BattleStep.Battle); ChangePhase EndPhase ]

    let private battlePhaseTransitionActions =
        [ ChangePhase MainPhase2; ChangePhase EndPhase ]

    let private battlePhaseActions (state: GameState) : GameAction list =
        match state.Phase with
        | BattlePhase BattleStep.Battle ->
            aggregateBattlePhaseActions state
            |> List.append battlePhaseTransitionActions
        | _ -> []

    let actions (state: GameState) : GameAction list =
        match state.GameOver with
        | Some _ -> []
        | None ->
            match state.PendingResolution with
            | Some (CardInput (_, choices, _)) -> choices
            | Some (FastActionWindow (choices, _, _)) -> choices
            | None ->
                match state.Phase with
                | MainPhase1 ->
                    mainPhaseActions state
                    |> List.append (mainPhase1TransitionActions state)
                | MainPhase2 ->
                    mainPhaseActions state
                    |> List.append [ ChangePhase EndPhase ]
                | BattlePhase BattleStep.Battle -> battlePhaseActions state
                | BattlePhase _ -> []
                | DrawPhase | StandbyPhase | EndPhase -> []

    let private applyActivate (state: GameState) (cardId: CardId) : Result<GameState, GameError> =
        match GameQueriesImpl.findCardLocation state cardId with
        | InHand player when player = state.PlayerTurn ->
            let zones = state.Zones.[player]

            match zones.Hand |> List.tryFind (fun card -> card.id = cardId) with
            | None -> Error (CardNotInHand cardId)
            | Some handCard ->
                if not (handCard.canActivate state) then
                    Error (CannotActivate cardId)
                else
                    match spellTypeOf handCard with
                    | Some SpellType.Field ->
                        resolveActivateFieldSpellFromHand state handCard.id
                        |> handleCardApplyResult handCard.id state RemainIdle
                    | Some SpellType.Normal | Some SpellType.Equip | None ->
                        let emptyZones = emptySpellTrapZoneIndices zones

                        resolveActivateFromHandIntoSpellTrapZone handCard.id emptyZones
                        |> handleCardApplyResult handCard.id state RemainIdle
        | OnField (player, zone) ->
            match findCardOnField state cardId with
            | None -> Error (CardNotOnField cardId)
            | Some fieldCard ->
                if not (fieldCard.canActivate state) then
                    Error (CannotActivate cardId)
                else
                    match activateFromFieldEvents state fieldCard player zone with
                    | Error error -> Error error
                    | Ok events ->
                        let afterReset = ChainController.resetPassStreak state
                        handleCardApplyResult fieldCard.id afterReset RemainIdle (
                            Ok (ActionResolution.Resolvable (fun _ -> events))
                        )
        | InHand _ -> Error (CardNotOnField cardId)
        | _ -> Error (CardNotOnField cardId)

    let apply (state: GameState) (action: GameAction) : Result<GameState, GameError> =
        if state.GameOver.IsSome then
            Error GameIsOver
        else
            match state.PendingResolution with
            | Some (CardInput (_sourceCardId, choices, continueWith)) ->
                if not (List.contains action choices) then
                    match action with
                    | SelectTarget target -> Error (InvalidSelectTarget target)
                    | _ -> Error (ActionNotAvailable action)
                else
                    continueWith action
                    |> Result.map (fun stateAfterInput ->
                        let afterLifo =
                            if
                                stateAfterInput.GameOver.IsNone
                                && stateAfterInput.PendingResolution.IsNone
                                && not stateAfterInput.Chain.IsEmpty
                            then
                                ChainController.resolveLIFO foldEvents stateAfterInput
                            else
                                stateAfterInput

                        tryResumeBattleDamage afterLifo)
            | Some (FastActionWindow (choices, _, _)) ->
                if not (List.contains action choices) then
                    Error (ActionNotAvailable action)
                else
                    match action with
                    | Pass -> Ok (ChainController.handlePass foldEvents state)
                    | Activate cardId ->
                        let afterReset = ChainController.resetPassStreak state
                        applyActivate afterReset cardId
                    | _ -> Error (ActionNotAvailable action)
            | None ->
                match action with
                | NormalSummon handCardId ->
                    if not (canPerformMainPhaseAction state) then
                        Error (ActionNotAvailable action)
                    else
                        let zones = getPlayerTurnZones state

                        match zones.Hand |> List.tryFind (fun card -> card.id = handCardId) with
                        | None -> Error (CardNotInHand handCardId)
                        | Some handCard ->
                            match SummonPipeline.declareNormalSummon state handCard with
                            | Error e -> Error e
                            | Ok resolution ->
                                handleCardApplyResult handCard.id state OpenOpportunityWindow (Ok resolution)
                | GameAction.Set handCardId ->
                    if not (canPerformMainPhaseAction state) then
                        Error (ActionNotAvailable action)
                    else
                        let zones = getPlayerTurnZones state

                        match zones.Hand |> List.tryFind (fun card -> card.id = handCardId) with
                        | None -> Error (CardNotInHand handCardId)
                        | Some handCard ->
                            match handCard.info with
                            | CardInfo.Monster _ ->
                                match SummonPipeline.declareNormalSet state handCard with
                                | Error e -> Error e
                                | Ok resolution ->
                                    handleCardApplyResult handCard.id state OpenOpportunityWindow (Ok resolution)
                            | CardInfo.Spell _ ->
                                if not (handCard.canSet state) then
                                    Error (ActionNotAvailable action)
                                else
                                    match spellTypeOf handCard with
                                    | None -> Error (ActionNotAvailable action)
                                    | Some SpellType.Normal | Some SpellType.Equip ->
                                        match resolveSetNormalSpellTrap handCard.id (emptySpellTrapZoneIndices zones) with
                                        | Error e -> Error e
                                        | Ok resolution ->
                                            handleCardApplyResult handCard.id state OpenOpportunityWindow (Ok resolution)
                                    | Some SpellType.Field ->
                                        let stateAfterDestroy = destroyOwnFieldZoneOccupant state

                                        handleCardApplyResult handCard.id stateAfterDestroy OpenOpportunityWindow (
                                            Ok (ActionResolution.Resolvable (fun _ -> [ FieldSpellSet (handCard.id, FaceDown) ]))
                                        )
                            | CardInfo.Trap _ ->
                                if not (handCard.canSet state) then
                                    Error (ActionNotAvailable action)
                                else
                                    match resolveSetNormalSpellTrap handCard.id (emptySpellTrapZoneIndices zones) with
                                    | Error e -> Error e
                                    | Ok resolution ->
                                        handleCardApplyResult handCard.id state OpenOpportunityWindow (Ok resolution)
                | SelectTarget _ ->
                    Error (ActionNotAvailable action)
                | FlipSummon cardId ->
                    if not (canPerformMainPhaseAction state) then
                        Error (ActionNotAvailable action)
                    else
                        match GameQueriesImpl.findFieldMonsterByCardId state cardId with
                        | None -> Error (CardNotOnField cardId)
                        | Some (player, _, _) when player <> state.PlayerTurn ->
                            Error (CardNotOnField cardId)
                        | Some (_, _, fieldMonster) ->
                            PositionEligibility.validateFlipSummon state fieldMonster.Card.id
                            |> handleCardApplyResult fieldMonster.Card.id state OpenOpportunityWindow
                | ChangePosition cardId ->
                    if not (canPerformMainPhaseAction state) then
                        Error (ActionNotAvailable action)
                    else
                        match GameQueriesImpl.findFieldMonsterByCardId state cardId with
                        | None -> Error (CardNotOnField cardId)
                        | Some (player, _, _) when player <> state.PlayerTurn ->
                            Error (CardNotOnField cardId)
                        | Some (_, _, fieldMonster) ->
                            match PositionEligibility.validateChangePosition state fieldMonster.Card.id with
                            | Error e -> Error e
                            | Ok resolution ->
                                handleCardApplyResult fieldMonster.Card.id state OpenOpportunityWindow (Ok resolution)
                | ChangePhase (BattlePhase BattleStep.Battle) ->
                    match state.Phase with
                    | MainPhase1 when state.TurnNumber = 1 -> Error BattlePhaseNotAllowedOnTurnOne
                    | MainPhase1 ->
                        Ok (
                            ChainController.openOpportunityWindow state (Some (fun s ->
                                eventResolver.ResolveEvent s (PhaseChanged (BattlePhase BattleStep.Battle))))
                        )
                    | _ -> Error (ActionNotAvailable action)
                | ChangePhase MainPhase2 ->
                    match state.Phase with
                    | BattlePhase BattleStep.Battle ->
                        Ok (
                            ChainController.openOpportunityWindow state (Some (fun s ->
                                eventResolver.ResolveEvent s (PhaseChanged MainPhase2)))
                        )
                    | BattlePhase (BattleStep.Damage _) | BattlePhase BattleStep.Start | BattlePhase BattleStep.End ->
                        Error (ActionNotAvailable action)
                    | _ -> Error (ActionNotAvailable action)
                | ChangePhase EndPhase ->
                    let applyEndTurn (s: GameState) =
                        let afterTurnEnded = eventResolver.FoldEvents s [ TurnEnded ]

                        if afterTurnEnded.GameOver.IsSome then
                            afterTurnEnded
                        else
                            let afterEndPhase = eventResolver.ResolveEvent afterTurnEnded (PhaseChanged EndPhase)

                            if afterEndPhase.GameOver.IsSome then
                                afterEndPhase
                            else
                                let afterDraw = eventResolver.ResolveEvent afterEndPhase (PhaseChanged DrawPhase)

                                if afterDraw.GameOver.IsSome then
                                    afterDraw
                                else
                                    eventResolver.ResolveEvent afterDraw (PhaseChanged MainPhase1)

                    match state.Phase with
                    | MainPhase1 | MainPhase2 | BattlePhase BattleStep.Battle ->
                        Ok (ChainController.openOpportunityWindow state (Some applyEndTurn))
                    | BattlePhase (BattleStep.Damage _) | BattlePhase BattleStep.Start | BattlePhase BattleStep.End ->
                        Error (ActionNotAvailable action)
                    | _ -> Error (ActionNotAvailable action)
                | ChangePhase _ ->
                    Error (ActionNotAvailable action)
                | Attack (attackerCardId, target) ->
                    resolveAttack state attackerCardId target
                | Activate cardId ->
                    if not (canPerformMainPhaseAction state) then
                        Error (ActionNotAvailable action)
                    else
                        applyActivate state cardId
                | SpecialSummon handCardId ->
                    if not (canPerformMainPhaseAction state) then
                        Error (ActionNotAvailable action)
                    else
                        let zones = getPlayerTurnZones state

                        match zones.Hand |> List.tryFind (fun card -> card.id = handCardId) with
                        | None -> Error (CardNotInHand handCardId)
                        | Some handCard ->
                            if not (handCard.canSpecialSummon state) then
                                Error (ActionNotAvailable action)
                            else
                                SummonPipeline.declareSpecialSummon state handCard
                                |> handleCardApplyResult handCard.id state RemainIdle
                | SelectSummonPosition _ ->
                    Error (ActionNotAvailable action)
                | Pass ->
                    Error (ActionNotAvailable Pass)

    let applyEvents (state: GameState) (events: Events) : GameState =
        foldEvents state events
