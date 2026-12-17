namespace YugiohBot.Duel

module internal Game =

    open YugiohBot.Board
    open Board

    open YugiohBot.Duel
    open YugiohBot.Shuffle

    let private openingHandSize = 5
    let private startingLifePoints = 8000
    let private monsterZoneCount = 5
    let private spellTrapZoneCount = 5
    let private emptyMonsterZones = List.init monsterZoneCount (fun _ -> None)
    let private emptySpellTrapZones = List.init spellTrapZoneCount (fun _ -> None)
    let private initialLifePoints: PlayerPair<int> =
        { Player1 = startingLifePoints; Player2 = startingLifePoints }

    let private opponentOf = DuelStateAccess.opponent

    let private shouldSkipDraw (state: DuelState) =
        DuelStateAccess.turnNumber state = 1

    let private shouldSkipDrawGs (state: GameState) =
        state.TurnNumber = 1

    let private idleAfterPhase (state: GameState) : GameState =
        { state with
            PendingResolution = None
            AnsweringPlayer = state.PlayerTurn }

    let private isValidZoneIndex zoneIndex =
        zoneIndex >= 0 && zoneIndex < monsterZoneCount

    let private getPlayerTurnZones (state: DuelState) =
        BoardQueries.playerTurnZones state.Board

    let private findCardOnField (state: DuelState) (cardId: CardId) : Card option =
        let zones = DuelStateAccess.zones state

        let dataOpt =
            match BoardQueries.findCardLocation state.Board cardId with
            | Some (BoardQueries.OnField (player, FieldZone.MonsterZone zoneIndex)) ->
                (PlayerPair.get player zones).MonsterZones.[zoneIndex] |> Option.map (fun monster -> monster.Card)
            | Some (BoardQueries.OnField (player, FieldZone.SpellTrapZone zoneIndex)) ->
                (PlayerPair.get player zones).SpellTrapZones.[zoneIndex] |> Option.map (fun spellTrap -> spellTrap.Card)
            | Some (BoardQueries.OnField (player, FieldSpellZone)) ->
                (PlayerPair.get player zones).FieldZone |> Option.map (fun fieldSpell -> fieldSpell.Card)
            | _ -> None

        dataOpt |> Option.bind (DuelStateAccess.tryGetCard state)

    let private opponentHasMonsters (state: DuelState) =
        let opponent = opponentOf (DuelStateAccess.playerTurn state)
        let zones = DuelStateAccess.zones state
        (PlayerPair.get opponent zones).MonsterZones |> List.exists Option.isSome

    let private boardOf (state: DuelState) =
        DuelStateAccess.board state

    let isControlEvent = function
        | EnterDrawPhase
        | EnterMainPhase1
        | EnterBattlePhaseStart
        | EnterBattleStep
        | EnterBattlePhaseEnd
        | Event.EnterMainPhase2
        | GameOver _
        | Resolved _
        | EnterStartOfDamageStep _
        | EnterBeforeDamageCalculation _
        | EnterDamageCalculation _
        | EnterAfterDamageCalculation _
        | EnterEndOfDamageStep _ -> true
        | _ -> false

    // Call-scoped accumulator for board-changing events, newest first. Public history lives only
    // on DuelState. AsyncLocal keeps concurrent property / TickSpec runs from sharing one list;
    // prepending to the ref keeps recording O(new events) with no copy on sync.
    let private historySession = System.Threading.AsyncLocal<Events ref>()

    let private recordBoardChangingEvent (event: Event) =
        let acc = historySession.Value

        if not (isNull (box acc)) then
            acc.Value <- event :: acc.Value

    let private syncEventHistory (state: DuelState) : DuelState =
        let acc = historySession.Value

        if isNull (box acc) then
            state
        else
            { state with RecentEvents = acc.Value }

    let private withHistorySession (seed: Events) (body: unit -> Result<DuelState, DuelError>) : Result<DuelState, DuelError> =
        let acc = ref seed
        let previous = historySession.Value
        historySession.Value <- acc

        try
            match body () with
            | Ok state -> Ok (syncEventHistory state)
            | Error e -> Error e
        finally
            historySession.Value <- previous

    let internal applyEvent (state: GameState) (event: Event) : Result<GameState, DuelError> =
        let before = CardDataProjection.ofGameStateBoardFields state

        CardDataProjection.applyBoardEvents state [ event ]
        |> Result.mapError BoardApply
        |> Result.map (fun after ->
            let afterBoard = CardDataProjection.ofGameStateBoardFields after

            if afterBoard <> before then
                recordBoardChangingEvent event

            after)

    let internal checkLifePointGameOver (state: GameState) : Result<GameState, DuelError> =
        state.LifePoints
        |> PlayerPair.toList
        |> List.tryFind (fun (_, lifePoints) -> lifePoints <= 0)
        |> function
            | None -> Ok state
            | Some (loser, _) ->
                let winner = opponentOf loser
                applyEvent state (GameOver (winner, LifePointsDepleted loser))

    let private isValidSpellTrapZoneIndex zoneIndex =
        zoneIndex >= 0 && zoneIndex < spellTrapZoneCount

    let private emptySpellTrapZoneIndices (zones: PlayerZones) =
        BoardQueries.emptySpellTrapZoneIndices zones

    let private spellTypeOf (card: Card) =
        match card.Data.info with
        | CardInfo.Spell (_, spellType) -> Some spellType
        | _ -> None

    let private eventResolver =
        EventResolver.create {
            ApplyEvent = applyEvent
            IsControlEvent = isControlEvent
            CheckLifePointGameOver = checkLifePointGameOver
        }

    let private fromGameState (duelState: DuelState) (gameState: GameState) : DuelState =
        DuelStateAccess.withGameState duelState (fun _ -> gameState)
        |> syncEventHistory

    let rec private foldEvents (state: DuelState) (events: Events) : Result<DuelState, DuelError> =
        eventResolver.FoldEvents (DuelStateAccess.toGameState state) events
        |> Result.map (fun after ->
            DuelStateAccess.withGameState state (fun _ -> after)
            |> syncEventHistory)

    and private foldEventsForChain (duelState: DuelState) (gameState: GameState) (events: Events) : Result<GameState, DuelError> =
        foldEvents (fromGameState duelState gameState) events
        |> Result.map DuelStateAccess.toGameState

    let private destroyOwnFieldZoneOccupant (state: DuelState) : Result<DuelState, DuelError> =
        let player = DuelStateAccess.playerTurn state
        let zones = DuelStateAccess.zones state

        match (PlayerPair.get player zones).FieldZone with
        | None -> Ok state
        | Some { Card = card } -> foldEvents state [ Destroyed card.id ]

    let private destroyOpponentFaceUpFieldSpell (state: DuelState) : Result<DuelState, DuelError> =
        let opponent = opponentOf (DuelStateAccess.playerTurn state)
        let zones = DuelStateAccess.zones state

        match (PlayerPair.get opponent zones).FieldZone with
        | Some { Position = FaceUp; Card = card } -> foldEvents state [ Destroyed card.id ]
        | _ -> Ok state

    let private resolveSetNormalSpellTrap (cardId: CardId) (player: PlayerId) (emptyZoneIndices: int list) : Result<ActionResolution, DuelError> =
        ZoneSelection.resolveEmptyZones
            emptyZoneIndices
            NoEmptySpellTrapZone
            Target.SpellTrapZone
            (fun zoneIndex -> [ Event.Set (cardId, FieldZone.SpellTrapZone zoneIndex, player) ])

    let private resolveActivateFromHandIntoSpellTrapZone (cardId: CardId) (player: PlayerId) (emptyZoneIndices: int list) : Result<ActionResolution, DuelError> =
        ZoneSelection.resolveEmptyZones
            emptyZoneIndices
            NoEmptySpellTrapZone
            Target.SpellTrapZone
            (fun zoneIndex -> [ Activated (cardId, FieldZone.SpellTrapZone zoneIndex, player) ])

    let private fieldSpellReplacementDestroyEvents (state: DuelState) : Event list =
        let player = DuelStateAccess.playerTurn state
        let opponent = opponentOf player
        let zones = DuelStateAccess.zones state

        [
            match (PlayerPair.get player zones).FieldZone with
            | Some { Card = card } -> yield Destroyed card.id
            | None -> ()

            match (PlayerPair.get opponent zones).FieldZone with
            | Some { Position = FaceUp; Card = card } -> yield Destroyed card.id
            | _ -> ()
        ]

    let private resolveActivateFieldSpellFromHand (state: DuelState) (cardId: CardId) : Result<ActionResolution, DuelError> =
        let player = DuelStateAccess.playerTurn state

        Ok (
            ActionResolution.Resolvable (fun _ -> (
                fieldSpellReplacementDestroyEvents state
                @ [ Activated (cardId, FieldSpellZone, player) ]
            ))
        )

    let private activateFromFieldEvents (state: DuelState) (card: Card) (player: PlayerId) (zone: FieldZone) : Result<Events, DuelError> =
        let zones = DuelStateAccess.zones state

        if player <> DuelStateAccess.answeringPlayer state then
            Error (CardNotOnField card.Data.id)
        else
            match zone with
            | FieldZone.SpellTrapZone zoneIndex ->
                match (PlayerPair.get player zones).SpellTrapZones.[zoneIndex] with
                | None -> Error (CardNotOnField card.Data.id)
                | Some { Position = FaceUp } -> Error (CardAlreadyFaceUp card.Data.id)
                | Some { Position = FaceDown } ->
                    Ok [ Activated (card.Data.id, FieldZone.SpellTrapZone zoneIndex, player) ]
            | FieldSpellZone ->
                match (PlayerPair.get player zones).FieldZone with
                | None -> Error (CardNotOnField card.Data.id)
                | Some { Position = FaceUp } -> Error (CardAlreadyFaceUp card.Data.id)
                | Some { Position = FaceDown } ->
                    let opponent = opponentOf player

                    let destroyEvents =
                        match (PlayerPair.get opponent zones).FieldZone with
                        | Some { Position = FaceUp; Card = oppCard } -> [ Destroyed oppCard.id ]
                        | _ -> []

                    Ok (destroyEvents @ [ Activated (card.Data.id, FieldSpellZone, player) ])
            | FieldZone.MonsterZone _ -> Error (CardNotOnField card.Data.id)

    let private tryEffects (state: DuelState) (data: CardData) : CardEffects option =
        Map.tryFind data.id (DuelStateAccess.effects state)

    let private aggregateMainPhaseActions (state: DuelState) : Action list =
        let zones = getPlayerTurnZones state
        let board = boardOf state

        let fromHand =
            zones.Hand
            |> List.collect (fun data ->
                match tryEffects state data with
                | None -> []
                | Some effects ->
                    [
                        if effects.canNormalSummon board then NormalSummon data.id
                        if effects.canSet board then Action.Set data.id
                        if effects.canActivate board then Activate data.id
                        if effects.canSpecialSummon board then SpecialSummon data.id
                    ])

        let fromSpellTrapField =
            zones.SpellTrapZones
            |> List.choose id
            |> List.collect (fun spellTrap ->
                let data = spellTrap.Card

                match tryEffects state data with
                | Some effects when spellTrap.Position = FaceDown && effects.canActivate board ->
                    [ Activate data.id ]
                | _ -> [])

        let fromFieldZone =
            zones.FieldZone
            |> Option.toList
            |> List.collect (fun fieldSpell ->
                let data = fieldSpell.Card

                match tryEffects state data with
                | Some effects when fieldSpell.Position = FaceDown && effects.canActivate board ->
                    [ Activate data.id ]
                | _ -> [])

        let fromField =
            zones.MonsterZones
            |> List.choose id
            |> List.collect (fun fieldMonster ->
                let cardId = fieldMonster.Card.id
                let gs = DuelStateAccess.toGameState state

                [
                    if PositionEligibility.canFlipSummon gs cardId then FlipSummon cardId
                    if PositionEligibility.canChangePosition gs cardId then ChangePosition cardId
                ])

        fromHand @ fromField @ fromSpellTrapField @ fromFieldZone

    let private enumerateAttackTargets (state: DuelState) (card: Card) : Action list =
        let board = boardOf state

        if not (card.Effects.canAttack board) then
            []
        else
            let opponent = opponentOf (DuelStateAccess.playerTurn state)
            let opponentZones = PlayerPair.get opponent (DuelStateAccess.zones state)

            let opponentMonsters =
                opponentZones.MonsterZones
                |> List.choose id
                |> List.map (fun monster -> monster.Card.id)

            let monsterTargets =
                opponentMonsters
                |> List.map (fun defenderCardId ->
                    Attack (card.Data.id, AttackTarget.Monster defenderCardId))

            let directTarget =
                if List.isEmpty opponentMonsters then
                    [ Attack (card.Data.id, Direct) ]
                else
                    []

            monsterTargets @ directTarget

    let private aggregateBattlePhaseActions (state: DuelState) : Action list =
        let zones = getPlayerTurnZones state

        zones.MonsterZones
        |> List.choose id
        |> List.collect (fun fieldMonster ->
            match DuelStateAccess.tryGetCard state fieldMonster.Card with
            | Some card -> enumerateAttackTargets state card
            | None -> [])

    let private battleHooks: BattlePipeline.Hooks = {
        FoldEvents = eventResolver.FoldEvents
        ReplayDeferredBattleFlip = eventResolver.ReplayDeferredBattleFlip
        CheckLifePointGameOver = checkLifePointGameOver
    }

    let private tryResumeBattleDamage (state: DuelState) : Result<DuelState, DuelError> =
        BattlePipeline.tryResumeBattleDamage battleHooks (DuelStateAccess.toGameState state)
        |> Result.map (fun gs -> fromGameState state gs)

    let private findDefender (state: GameState) defenderCardId =
        BattlePipeline.findDefender state defenderCardId

    let private foldGsFor (duelState: DuelState) (gs: GameState) (events: Events) : Result<GameState, DuelError> =
        foldEventsForChain duelState gs events

    /// <summary>
    /// Draw Phase path: EnterDrawPhase → Drawn? → D1/D2 → EnterMainPhase1.
    /// Turn 1 skips Drawn. Empty D1/D2 auto-skip.
    /// </summary>
    let private runDrawPhasePath (duelState: DuelState) (state: GameState) : Result<GameState, DuelError> =
        eventResolver.ResolveEvent state EnterDrawPhase
        |> Result.bind (fun afterDrawPhase ->
            if afterDrawPhase.GameOver.IsSome then
                Ok afterDrawPhase
            else
                let afterDrawnResult =
                    if shouldSkipDrawGs afterDrawPhase then
                        Ok afterDrawPhase
                    else
                        foldGsFor duelState afterDrawPhase [ Drawn (afterDrawPhase.PlayerTurn, 1) ]

                afterDrawnResult
                |> Result.bind (fun afterDrawn ->
                    if afterDrawn.GameOver.IsSome then
                        Ok afterDrawn
                    else
                        let onDComplete (s: GameState) =
                            eventResolver.ResolveEvent s EnterMainPhase1
                            |> Result.map idleAfterPhase

                        ChainController.enterD1 (foldGsFor duelState) onDComplete afterDrawn))

    /// <summary>
    /// End Phase path after leave windows: Event.EnterEndPhase → Ep1–Ep3 → TurnEnded → draw path.
    /// </summary>
    let private runEndPhasePath (duelState: DuelState) (state: GameState) : Result<GameState, DuelError> =
        eventResolver.ResolveEvent state Event.EnterEndPhase
        |> Result.bind (fun afterEndPhase ->
            if afterEndPhase.GameOver.IsSome then
                Ok afterEndPhase
            else
                let onEpComplete (s: GameState) =
                    eventResolver.FoldEvents s [ TurnEnded ]
                    |> Result.bind (fun afterTurnEnded ->
                        if afterTurnEnded.GameOver.IsSome then
                            Ok afterTurnEnded
                        else
                            runDrawPhasePath duelState afterTurnEnded)

                ChainController.enterEp1 (foldGsFor duelState) onEpComplete afterEndPhase)

    /// <summary>
    /// createGame / turn-1 draw path on <see cref="T:YugiohBot.Duel.DuelState"/> so RecentEvents records emitted events.
    /// </summary>
    let private advanceThroughDrawPhase (state: DuelState) : Result<DuelState, DuelError> =
        if (DuelStateAccess.gameOver state).IsSome then
            Ok state
        else
            foldEvents state [ EnterDrawPhase ]
            |> Result.bind (fun afterDrawPhase ->
                if (DuelStateAccess.gameOver afterDrawPhase).IsSome then
                    Ok afterDrawPhase
                else
                    let afterDrawnResult =
                        if shouldSkipDraw afterDrawPhase then
                            Ok afterDrawPhase
                        else
                            foldEvents afterDrawPhase [ Drawn (DuelStateAccess.playerTurn afterDrawPhase, 1) ]

                    afterDrawnResult
                    |> Result.bind (fun afterDrawn ->
                        if (DuelStateAccess.gameOver afterDrawn).IsSome then
                            Ok afterDrawn
                        else
                            let onDComplete (s: GameState) =
                                eventResolver.ResolveEvent s EnterMainPhase1
                                |> Result.map idleAfterPhase

                            ChainController.enterD1 (foldGsFor afterDrawn) onDComplete (DuelStateAccess.toGameState afterDrawn)
                            |> Result.map (fun gs -> fromGameState afterDrawn gs)
                            |> Result.bind (fun afterWindows ->
                                match DuelStateAccess.pendingResolution afterWindows with
                                | Some (FastActionWindow _)
                                | Some (CardInput _) -> Ok afterWindows
                                | None when DuelStateAccess.phase afterWindows = MainPhase1 ->
                                    // EnterMainPhase1 already applied (and recorded) via ResolveEvent.
                                    Ok afterWindows
                                | None -> foldEvents afterWindows [ EnterMainPhase1 ])))

    let private runEnterM2 (duelState: DuelState) (gs: GameState) : Result<GameState, DuelError> =
        ChainController.enterM2 (foldGsFor duelState) gs

    let private resumeAfterMainAction (_duelState: DuelState) (stateAfterEvents: DuelState) : Result<DuelState, DuelError> =
        if (DuelStateAccess.gameOver stateAfterEvents).IsSome then
            Ok stateAfterEvents
        elif (DuelStateAccess.pendingResolution stateAfterEvents).IsSome then
            Ok stateAfterEvents
        else
            let cleared =
                DuelStateAccess.withGameState stateAfterEvents (fun gs ->
                    { gs with PendingResolution = None })

            runEnterM2 cleared (DuelStateAccess.toGameState cleared)
            |> Result.map (fun gs -> fromGameState cleared gs)

    let rec private handleCardApplyResult
        (sourceCardId: CardId)
        (state: DuelState)
        (result: Result<ActionResolution, DuelError>)
        : Result<DuelState, DuelError> =
        match result with
        | Error error -> Error error
        | Ok resolution ->
            match resolution with
            | ActionResolution.AwaitingInput (choices, continueWith) ->
                Ok (
                    DuelStateAccess.withGameState state (fun gs ->
                        { gs with
                            PendingResolution =
                                Some (
                                    CardInput (
                                        sourceCardId,
                                        choices,
                                        fun action supplied ->
                                            continueWith action
                                            |> Result.bind (fun resolution ->
                                                // Recurse on the supplied state, not the one
                                                // captured when the effect paused.
                                                handleCardApplyResult
                                                    sourceCardId
                                                    (DuelStateAccess.withGameState state (fun _ -> supplied))
                                                    (Ok resolution))
                                            |> Result.map DuelStateAccess.toGameState
                                    )
                                ) }))
            | ActionResolution.Resolvable resolve ->
                let stateAfterContinue =
                    match DuelStateAccess.pendingResolution state with
                    | Some (FastActionWindow _) -> state
                    | Some (CardInput _)
                    | None ->
                        DuelStateAccess.withGameState state (fun gs ->
                            { gs with PendingResolution = None })

                if ChainController.isFaceUpSpellOrTrap (DuelStateAccess.toGameState stateAfterContinue) sourceCardId then
                    let registered =
                        fromGameState stateAfterContinue (
                            ChainController.registerActivation
                                (DuelStateAccess.toGameState stateAfterContinue)
                                sourceCardId
                                resolve)

                    let foldGs (gs: GameState) (events: Events) =
                        foldEventsForChain stateAfterContinue gs events

                    ChainController.afterChainLinkDeclared foldGs (DuelStateAccess.toGameState registered)
                    |> Result.map (fun gs -> fromGameState registered gs)
                    |> Result.bind tryResumeBattleDamage
                    |> Result.bind (fun stateAfter ->
                        if (DuelStateAccess.pendingResolution stateAfter).IsSome then
                            Ok stateAfter
                        else
                            resumeAfterMainAction stateAfterContinue stateAfter)
                else
                    let events = resolve (boardOf stateAfterContinue)

                    foldEvents stateAfterContinue events
                    |> Result.bind tryResumeBattleDamage
                    |> Result.bind (fun stateAfterEvents ->
                        if (DuelStateAccess.pendingResolution stateAfterEvents).IsSome then
                            Ok stateAfterEvents
                        else
                            resumeAfterMainAction stateAfterContinue stateAfterEvents)

    let private resolveAttack
        (state: DuelState)
        (attackerCardId: CardId)
        (target: AttackTarget)
        : Result<DuelState, DuelError> =
        let gs = DuelStateAccess.toGameState state
        let board = boardOf state

        if DuelStateAccess.phase state <> BattlePhase BattleStep.Battle then
            Error (ActionNotAvailable (Attack (attackerCardId, target)))
        else
            match BoardQueries.findFieldMonsterByCardId state.Board attackerCardId with
            | None -> Error (CardNotOnField attackerCardId)
            | Some (player, _, attacker) when player <> DuelStateAccess.playerTurn state ->
                Error (CardNotOnField attackerCardId)
            | Some (_, _, attacker) ->
                if attacker.Position <> FaceUpAttack then
                    Error (AttackerNotInAttackPosition attackerCardId)
                elif attacker.AttackedOnTurn = Some (DuelStateAccess.turnNumber state) then
                    Error (MonsterAlreadyAttacked attackerCardId)
                else
                    let canAttack =
                        match Map.tryFind attacker.Card.id gs.Effects with
                        | Some effects -> effects.canAttack board
                        | None -> false

                    if not canAttack then
                        Error (ActionNotAvailable (Attack (attackerCardId, target)))
                    else
                        match target with
                        | Direct when opponentHasMonsters state -> Error DirectAttackNotAllowed
                        | AttackTarget.Monster defenderCardId ->
                            match findDefender gs defenderCardId with
                            | Error e -> Error e
                            | Ok _ ->
                                foldEvents state [ DeclaredAttack (attacker.Card.id, target) ]
                                |> Result.bind (fun afterDeclared ->
                                    let onBbComplete (s: GameState) =
                                        BattlePipeline.runDamageTimingPipeline
                                            battleHooks
                                            s
                                            attacker.Card.id
                                            target

                                    ChainController.enterBb2
                                        (foldGsFor afterDeclared)
                                        onBbComplete
                                        (DuelStateAccess.toGameState afterDeclared)
                                    |> Result.map (fun afterBb -> fromGameState afterDeclared afterBb))
                        | Direct ->
                            foldEvents state [ DeclaredAttack (attacker.Card.id, target) ]
                            |> Result.bind (fun afterDeclared ->
                                let onBbComplete (s: GameState) =
                                    BattlePipeline.runDamageTimingPipeline
                                        battleHooks
                                        s
                                        attacker.Card.id
                                        target

                                ChainController.enterBb2
                                    (foldGsFor afterDeclared)
                                    onBbComplete
                                    (DuelStateAccess.toGameState afterDeclared)
                                |> Result.map (fun afterBb -> fromGameState afterDeclared afterBb))

    let private bindCardPool (cards: Card list) : Map<CardId, Card> =
        cards |> List.fold (fun pool card -> Map.add card.Data.id card pool) Map.empty

    let private traverseResultList (items: Result<'value, SetupError> list) : Result<'value list, SetupError> =
        items
        |> List.fold
            (fun acc next ->
                match acc, next with
                | Ok values, Ok value -> Ok (value :: values)
                | Error error, _
                | _, Error error -> Error error)
            (Ok [])
        |> Result.map List.rev

    let private collectBoardCardIds (state: DuelState) : CardId list =
        let fromZones =
            DuelStateAccess.zones state
            |> PlayerPair.toList
            |> List.collect (fun (_, zones) ->
                (zones.Deck |> List.map (fun card -> card.id))
                @ (zones.Hand |> List.map (fun card -> card.id))
                @ (zones.Graveyard |> List.map (fun card -> card.id))
                @ (zones.MonsterZones |> List.choose (Option.map (fun monster -> monster.Card.id)))
                @ (zones.SpellTrapZones |> List.choose (Option.map (fun spellTrap -> spellTrap.Card.id)))
                @ (zones.FieldZone |> Option.map (fun fieldSpell -> fieldSpell.Card.id) |> Option.toList))

        let fromVisibility =
            DuelStateAccess.additionalVisibility state
            |> List.map (fun visibility -> visibility.card.id)

        fromZones @ fromVisibility |> List.distinct

    let createGame (rng: System.Random) (firstPlayer: PlayerId) (player1Deck: Card list) (player2Deck: Card list) : Result<DuelState, SetupError> =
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
                let p1Shuffled = Shuffle.shuffle rng player1Deck
                let p2Shuffled = Shuffle.shuffle rng player2Deck
                let p1Hand, p1Rest = List.splitAt openingHandSize p1Shuffled
                let p2Hand, p2Rest = List.splitAt openingHandSize p2Shuffled

                let zones: PlayerPair<PlayerZones> = {
                    Player1 =
                        {
                            Deck = CardDataProjection.ofCardList p1Rest
                            Hand = CardDataProjection.ofCardList p1Hand
                            MonsterZones = emptyMonsterZones
                            SpellTrapZones = emptySpellTrapZones
                            FieldZone = None
                            Graveyard = []
                            NormalSummonOnTurn = None
                        }
                    Player2 =
                        {
                            Deck = CardDataProjection.ofCardList p2Rest
                            Hand = CardDataProjection.ofCardList p2Hand
                            MonsterZones = emptyMonsterZones
                            SpellTrapZones = emptySpellTrapZones
                            FieldZone = None
                            Graveyard = []
                            NormalSummonOnTurn = None
                        }
                }

                let board =
                    Board.create
                        firstPlayer
                        1
                        StandbyPhase
                        zones
                        initialLifePoints

                let effects = CardDataProjection.effectsMap (p1Shuffled @ p2Shuffled)
                let initialState = DuelStateAccess.createInitial board effects firstPlayer []

                match withHistorySession [] (fun () -> advanceThroughDrawPhase initialState) with
                | Ok s -> Ok s
                | Error e -> invalidOp $"Board apply failed during createGame draw advance: {e}"

    let createOnGoingGame
        (_rng: System.Random)
        (player1Cards: Card list)
        (player2Cards: Card list)
        (state: DuelState)
        : Result<DuelState, SetupError> =
        let cardPool =
            bindCardPool player1Cards
            |> Map.fold (fun pool cardId card -> Map.add cardId card pool) (bindCardPool player2Cards)

        let reboundEffects =
            collectBoardCardIds state
            |> List.map (fun cardId ->
                match Map.tryFind cardId cardPool with
                | Some card -> Ok (cardId, card.Effects)
                | None -> Error (MissingCardEffects cardId))
            |> traverseResultList
            |> Result.map Map.ofList

        match reboundEffects with
        | Ok effects -> Ok { state with Effects = effects }
        | Error error -> Error error

    let private canPerformMainPhaseAction (state: DuelState) =
        BoardQueries.isMainPhase state.Board

    let private mainPhaseActions (state: DuelState) : Action list =
        aggregateMainPhaseActions state

    let private mainPhase1TransitionActions (state: DuelState) : Action list =
        if DuelStateAccess.turnNumber state = 1 then
            [ Action.EnterEndPhase ]
        else
            [ EnterBattlePhase; Action.EnterEndPhase ]

    let private battlePhaseTransitionActions =
        [ Action.EnterMainPhase2; Action.EnterEndPhase ]

    let private battlePhaseActions (state: DuelState) : Action list =
        match DuelStateAccess.phase state with
        | BattlePhase BattleStep.Battle ->
            aggregateBattlePhaseActions state
            |> List.append battlePhaseTransitionActions
        | _ -> []

    let actions (state: DuelState) : Action list =
        match DuelStateAccess.gameOver state with
        | Some _ -> []
        | None ->
            match DuelStateAccess.pendingResolution state with
            | Some (CardInput (_, choices, _)) -> choices
            | Some (FastActionWindow (_, choices, _, _)) -> choices
            | None ->
                match DuelStateAccess.phase state with
                | MainPhase1 ->
                    mainPhaseActions state
                    |> List.append (mainPhase1TransitionActions state)
                | MainPhase2 ->
                    mainPhaseActions state
                    |> List.append [ Action.EnterEndPhase ]
                | BattlePhase BattleStep.Battle -> battlePhaseActions state
                | BattlePhase _ -> []
                | DrawPhase | StandbyPhase | EndPhase -> []

    let private applyActivate (state: DuelState) (cardId: CardId) : Result<DuelState, DuelError> =
        let board = boardOf state
        let zonesMap = DuelStateAccess.zones state

        match BoardQueries.findCardLocation state.Board cardId with
        | Some (BoardQueries.InHand player) when player = DuelStateAccess.playerTurn state ->
            let zones = PlayerPair.get player zonesMap

            match zones.Hand |> List.tryFind (fun card -> card.id = cardId) with
            | None -> Error (CardNotInHand cardId)
            | Some handCardData ->
                let handCard = DuelStateAccess.requireCard state handCardData

                if not (handCard.Effects.canActivate board) then
                    Error (CannotActivate cardId)
                else
                    match spellTypeOf handCard with
                    | Some SpellType.Field ->
                        resolveActivateFieldSpellFromHand state handCard.Data.id
                        |> handleCardApplyResult handCard.Data.id state
                    | Some SpellType.Normal | Some SpellType.Equip | None ->
                        let emptyZones = emptySpellTrapZoneIndices zones

                        resolveActivateFromHandIntoSpellTrapZone handCard.Data.id player emptyZones
                        |> handleCardApplyResult handCard.Data.id state
        | Some (BoardQueries.OnField (player, zone)) ->
            match findCardOnField state cardId with
            | None -> Error (CardNotOnField cardId)
            | Some fieldCard ->
                if not (fieldCard.Effects.canActivate board) then
                    Error (CannotActivate cardId)
                else
                    match activateFromFieldEvents state fieldCard player zone with
                    | Error error -> Error error
                    | Ok events ->
                        handleCardApplyResult fieldCard.Data.id state (
                            Ok (ActionResolution.Resolvable (fun _ -> events))
                        )
        | Some (BoardQueries.InHand _) -> Error (CardNotOnField cardId)
        | _ -> Error (CardNotOnField cardId)

    let apply (state: DuelState) (action: Action) : Result<DuelState, DuelError> =
        withHistorySession state.RecentEvents (fun () ->
        if (DuelStateAccess.gameOver state).IsSome then
            Error GameIsOver
        else
            match DuelStateAccess.pendingResolution state with
            | Some (CardInput (_sourceCardId, choices, onChoice)) ->
                if not (List.contains action choices) then
                    match action with
                    | SelectTarget target -> Error (InvalidSelectTarget target)
                    | _ -> Error (ActionNotAvailable action)
                else
                    onChoice action (DuelStateAccess.toGameState state)
                    |> Result.bind (fun stateAfterInputGs ->
                        let stateAfterInput =
                            DuelStateAccess.withGameState state (fun _ -> stateAfterInputGs)
                            |> syncEventHistory

                        let afterLifoResult =
                            if
                                (DuelStateAccess.gameOver stateAfterInput).IsNone
                                && (DuelStateAccess.pendingResolution stateAfterInput).IsNone
                                && not (DuelStateAccess.chain stateAfterInput).IsEmpty
                            then
                                ChainController.resolveLIFO
                                    (fun gs events -> foldEventsForChain state gs events)
                                    (fun s ->
                                        match s.Phase with
                                        | MainPhase1
                                        | MainPhase2 -> runEnterM2 state s
                                        | _ ->
                                            Ok
                                                { s with
                                                    PendingResolution = None
                                                    AnsweringPlayer = s.PlayerTurn })
                                    (DuelStateAccess.toGameState stateAfterInput)
                                |> Result.map (fun gs -> fromGameState stateAfterInput gs)
                            else
                                Ok stateAfterInput

                        afterLifoResult |> Result.bind tryResumeBattleDamage)
            | Some (FastActionWindow (_, choices, _, _)) ->
                if not (List.contains action choices) then
                    Error (ActionNotAvailable action)
                else
                    match action with
                    | Pass ->
                        ChainController.handlePass (fun gs events -> foldEventsForChain state gs events) (DuelStateAccess.toGameState state)
                        |> Result.map (fun gs -> fromGameState state gs)
                    | Activate cardId ->
                        applyActivate state cardId
                    | _ -> Error (ActionNotAvailable action)
            | None ->
                let gs = DuelStateAccess.toGameState state
                let board = boardOf state

                match action with
                | NormalSummon handCardId ->
                    if not (canPerformMainPhaseAction state) then
                        Error (ActionNotAvailable action)
                    else
                        let zones = getPlayerTurnZones state

                        match zones.Hand |> List.tryFind (fun card -> card.id = handCardId) with
                        | None -> Error (CardNotInHand handCardId)
                        | Some handCardData ->
                            let handCard = DuelStateAccess.requireCard state handCardData

                            match SummonPipeline.declareNormalSummon gs handCard with
                            | Error e -> Error e
                            | Ok resolution ->
                                handleCardApplyResult handCard.Data.id state (Ok resolution)
                | Action.Set handCardId ->
                    if not (canPerformMainPhaseAction state) then
                        Error (ActionNotAvailable action)
                    else
                        let player = DuelStateAccess.playerTurn state
                        let zones = getPlayerTurnZones state

                        match zones.Hand |> List.tryFind (fun card -> card.id = handCardId) with
                        | None -> Error (CardNotInHand handCardId)
                        | Some handCardData ->
                            let handCard = DuelStateAccess.requireCard state handCardData

                            match handCard.Data.info with
                            | CardInfo.Monster _ ->
                                match SummonPipeline.declareNormalSet gs handCard with
                                | Error e -> Error e
                                | Ok resolution ->
                                    handleCardApplyResult handCard.Data.id state (Ok resolution)
                            | CardInfo.Spell _ ->
                                if not (handCard.Effects.canSet board) then
                                    Error (ActionNotAvailable action)
                                else
                                    match spellTypeOf handCard with
                                    | None -> Error (ActionNotAvailable action)
                                    | Some SpellType.Normal | Some SpellType.Equip ->
                                        match resolveSetNormalSpellTrap handCard.Data.id player (emptySpellTrapZoneIndices zones) with
                                        | Error e -> Error e
                                        | Ok resolution ->
                                            handleCardApplyResult handCard.Data.id state (Ok resolution)
                                    | Some SpellType.Field ->
                                        destroyOwnFieldZoneOccupant state
                                        |> Result.bind (fun stateAfterDestroy ->
                                            handleCardApplyResult handCard.Data.id stateAfterDestroy (
                                                Ok (ActionResolution.Resolvable (fun _ -> [
                                                    Event.Set (handCard.Data.id, FieldSpellZone, player)
                                                ]))
                                            ))
                            | CardInfo.Trap _ ->
                                if not (handCard.Effects.canSet board) then
                                    Error (ActionNotAvailable action)
                                else
                                    match resolveSetNormalSpellTrap handCard.Data.id player (emptySpellTrapZoneIndices zones) with
                                    | Error e -> Error e
                                    | Ok resolution ->
                                        handleCardApplyResult handCard.Data.id state (Ok resolution)
                | SelectTarget _ ->
                    Error (ActionNotAvailable action)
                | FlipSummon cardId ->
                    if not (canPerformMainPhaseAction state) then
                        Error (ActionNotAvailable action)
                    else
                        match BoardQueries.findFieldMonsterByCardId state.Board cardId with
                        | None -> Error (CardNotOnField cardId)
                        | Some (player, _, _) when player <> DuelStateAccess.playerTurn state ->
                            Error (CardNotOnField cardId)
                        | Some (_, _, fieldMonster) ->
                            PositionEligibility.validateFlipSummon gs fieldMonster.Card.id
                            |> handleCardApplyResult fieldMonster.Card.id state
                | ChangePosition cardId ->
                    if not (canPerformMainPhaseAction state) then
                        Error (ActionNotAvailable action)
                    else
                        match BoardQueries.findFieldMonsterByCardId state.Board cardId with
                        | None -> Error (CardNotOnField cardId)
                        | Some (player, _, _) when player <> DuelStateAccess.playerTurn state ->
                            Error (CardNotOnField cardId)
                        | Some (_, _, fieldMonster) ->
                            match PositionEligibility.validateChangePosition gs fieldMonster.Card.id with
                            | Error e -> Error e
                            | Ok resolution ->
                                handleCardApplyResult fieldMonster.Card.id state (Ok resolution)
                | EnterBattlePhase ->
                    match DuelStateAccess.phase state with
                    | MainPhase1 when DuelStateAccess.turnNumber state = 1 -> Error BattlePhaseNotAllowedOnTurnOne
                    | MainPhase1 ->
                        let commit (s: GameState) : Result<GameState, DuelError> =
                            eventResolver.ResolveEvent s EnterBattlePhaseStart
                            |> Result.bind (fun afterStart ->
                                let onBsComplete (s2: GameState) =
                                    eventResolver.ResolveEvent s2 EnterBattleStep
                                    |> Result.map idleAfterPhase

                                ChainController.enterBs1 (foldGsFor state) onBsComplete afterStart)

                        let afterActivate = runEnterM2 state

                        ChainController.openOpportunityWindow
                            (DuelStateAccess.toGameState state)
                            afterActivate
                            commit
                        |> Result.map (fun gs -> fromGameState state gs)
                    | _ -> Error (ActionNotAvailable action)
                | Action.EnterMainPhase2 ->
                    match DuelStateAccess.phase state with
                    | BattlePhase BattleStep.Battle ->
                        let commit (s: GameState) : Result<GameState, DuelError> =
                            eventResolver.ResolveEvent s EnterBattlePhaseEnd
                            |> Result.bind (fun afterEnd ->
                                let onBesComplete (s2: GameState) =
                                    eventResolver.ResolveEvent s2 Event.EnterMainPhase2
                                    |> Result.map idleAfterPhase

                                ChainController.enterBes1 (foldGsFor state) onBesComplete afterEnd)

                        // Activate during leave cancels the phase change; resume Battle idle via M2-style windows.
                        let afterActivate = runEnterM2 state

                        ChainController.openOpportunityWindow
                            (DuelStateAccess.toGameState state)
                            afterActivate
                            commit
                        |> Result.map (fun gs -> fromGameState state gs)
                    | BattlePhase (BattleStep.Damage _) | BattlePhase BattleStep.Start | BattlePhase BattleStep.End ->
                        Error (ActionNotAvailable action)
                    | _ -> Error (ActionNotAvailable action)
                | Action.EnterEndPhase ->
                    let applyEndTurn (s: GameState) =
                        runEndPhasePath state s

                    let afterActivate = runEnterM2 state

                    match DuelStateAccess.phase state with
                    | MainPhase1 | MainPhase2 ->
                        ChainController.openOpportunityWindow
                            (DuelStateAccess.toGameState state)
                            afterActivate
                            applyEndTurn
                        |> Result.map (fun gs -> fromGameState state gs)
                    | BattlePhase BattleStep.Battle ->
                        let commit (s: GameState) : Result<GameState, DuelError> =
                            eventResolver.ResolveEvent s EnterBattlePhaseEnd
                            |> Result.bind (fun afterEnd ->
                                ChainController.enterBes1 (foldGsFor state) applyEndTurn afterEnd)

                        ChainController.openOpportunityWindow
                            (DuelStateAccess.toGameState state)
                            afterActivate
                            commit
                        |> Result.map (fun gs -> fromGameState state gs)
                    | BattlePhase (BattleStep.Damage _) | BattlePhase BattleStep.Start | BattlePhase BattleStep.End ->
                        Error (ActionNotAvailable action)
                    | _ -> Error (ActionNotAvailable action)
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
                        | Some handCardData ->
                            let handCard = DuelStateAccess.requireCard state handCardData

                            if not (handCard.Effects.canSpecialSummon board) then
                                Error (ActionNotAvailable action)
                            else
                                SummonPipeline.declareSpecialSummon gs handCard
                                |> handleCardApplyResult handCard.Data.id state
                | SelectSummonPosition _ ->
                    Error (ActionNotAvailable action)
                | Pass ->
                    Error (ActionNotAvailable Pass)
        )

    let applyEvents (state: DuelState) (events: Events) : Result<DuelState, DuelError> =
        withHistorySession state.RecentEvents (fun () -> foldEvents state events)
