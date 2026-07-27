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

    let private shouldSkipDraw (state: DuelState) =
        DuelStateAccess.turnNumber state = 1

    let private advanceToMainPhase1 (state: DuelState) : DuelState =
        if (DuelStateAccess.gameOver state).IsSome then
            state
        elif shouldSkipDraw state then
            DuelStateAccess.applyBoardEvents state [ PhaseChanged MainPhase1 ]
        else
            DuelStateAccess.applyBoardEvents state [
                Drawn (DuelStateAccess.answeringPlayer state, 1)
                PhaseChanged MainPhase1
            ]

    let private isValidZoneIndex zoneIndex =
        zoneIndex >= 0 && zoneIndex < monsterZoneCount

    let private getPlayerTurnZones (state: DuelState) =
        GameQueriesImpl.playerTurnZones state

    let private findCardOnField (state: DuelState) (cardId: CardId) : Card option =
        let zones = DuelStateAccess.zones state

        match GameQueriesImpl.findCardLocation state cardId with
        | OnField (player, FieldZone.MonsterZone zoneIndex) ->
            zones.[player].MonsterZones.[zoneIndex] |> Option.map (fun monster -> monster.Card)
        | OnField (player, FieldZone.SpellTrapZone zoneIndex) ->
            zones.[player].SpellTrapZones.[zoneIndex] |> Option.map (fun spellTrap -> spellTrap.Card)
        | OnField (player, FieldSpellZone) ->
            zones.[player].FieldZone |> Option.map (fun fieldSpell -> fieldSpell.Card)
        | _ -> None

    let private opponentHasMonsters (state: DuelState) =
        let opponent = opponentOf (DuelStateAccess.playerTurn state)
        let zones = DuelStateAccess.zones state
        zones.[opponent].MonsterZones |> List.exists Option.isSome

    let internal checkLifePointGameOver (state: GameState) : GameState =
        state.LifePoints
        |> Map.toList
        |> List.tryFind (fun (_, lifePoints) -> lifePoints <= 0)
        |> function
            | None -> state
            | Some (loser, _) ->
                let winner = opponentOf loser
                CardDataProjection.applyBoardEvents state [ GameOver (winner, LifePointsDepleted loser) ]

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
        CardDataProjection.applyBoardEvents state [ event ]

    let private eventResolver =
        EventResolver.create {
            ApplyEvent = applyEvent
            IsControlEvent = isControlEvent
            CheckLifePointGameOver = checkLifePointGameOver
        }

    let private fromGameState (duelState: DuelState) (gameState: GameState) : DuelState =
        DuelStateAccess.withGameState duelState (fun _ -> gameState)

    let rec private foldEvents (state: DuelState) (events: Events) : DuelState =
        let after = eventResolver.FoldEvents (DuelStateAccess.toGameState state) events
        DuelStateAccess.appendEventHistory (DuelStateAccess.withGameState state (fun _ -> after)) events

    and private foldEventsForChain (duelState: DuelState) (gameState: GameState) (events: Events) : GameState =
        foldEvents (fromGameState duelState gameState) events
        |> DuelStateAccess.toGameState

    let private destroyOwnFieldZoneOccupant (state: DuelState) : DuelState =
        let player = DuelStateAccess.playerTurn state
        let zones = DuelStateAccess.zones state

        match zones.[player].FieldZone with
        | None -> state
        | Some { Card = card } -> foldEvents state [ Destroyed card.id ]

    let private destroyOpponentFaceUpFieldSpell (state: DuelState) : DuelState =
        let opponent = opponentOf (DuelStateAccess.playerTurn state)
        let zones = DuelStateAccess.zones state

        match zones.[opponent].FieldZone with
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

    let private fieldSpellReplacementDestroyEvents (state: DuelState) : GameEvent list =
        let player = DuelStateAccess.playerTurn state
        let opponent = opponentOf player
        let zones = DuelStateAccess.zones state

        [
            match zones.[player].FieldZone with
            | Some { Card = card } -> yield Destroyed card.id
            | None -> ()

            match zones.[opponent].FieldZone with
            | Some { Position = FaceUp; Card = card } -> yield Destroyed card.id
            | _ -> ()
        ]

    let private resolveActivateFieldSpellFromHand (state: DuelState) (cardId: CardId) : Result<ActionResolution, GameError> =
        Ok (
            ActionResolution.Resolvable (fun _ -> (
                fieldSpellReplacementDestroyEvents state
                @ [ FieldSpellSet (cardId, FaceUp); Activated cardId ]
            ))
        )

    let private activateFromFieldEvents (state: DuelState) (card: Card) (player: PlayerId) (zone: FieldZone) : Result<Events, GameError> =
        let zones = DuelStateAccess.zones state

        if player <> DuelStateAccess.answeringPlayer state then
            Error (CardNotOnField card.id)
        else
            match zone with
            | FieldZone.SpellTrapZone zoneIndex ->
                match zones.[player].SpellTrapZones.[zoneIndex] with
                | None -> Error (CardNotOnField card.id)
                | Some { Position = FaceUp } -> Error (CardAlreadyFaceUp card.id)
                | Some { Position = FaceDown } -> Ok [ Activated card.id ]
            | FieldSpellZone ->
                match zones.[player].FieldZone with
                | None -> Error (CardNotOnField card.id)
                | Some { Position = FaceUp } -> Error (CardAlreadyFaceUp card.id)
                | Some { Position = FaceDown } ->
                    let opponent = opponentOf player

                    let destroyEvents =
                        match zones.[opponent].FieldZone with
                        | Some { Position = FaceUp; Card = oppCard } -> [ Destroyed oppCard.id ]
                        | _ -> []

                    Ok (destroyEvents @ [ Activated card.id ])
            | FieldZone.MonsterZone _ -> Error (CardNotOnField card.id)

    let private aggregateMainPhaseActions (state: DuelState) : GameAction list =
        let zones = getPlayerTurnZones state
        let gs = DuelStateAccess.toGameState state

        let fromHand =
            zones.Hand
            |> List.collect (fun card ->
                [
                    if card.canNormalSummon gs then NormalSummon card.id
                    if card.canSet gs then GameAction.Set card.id
                    if card.canActivate gs then Activate card.id
                    if card.canSpecialSummon gs then SpecialSummon card.id
                ])

        let fromSpellTrapField =
            zones.SpellTrapZones
            |> List.choose id
            |> List.collect (fun spellTrap ->
                let card = spellTrap.Card

                [
                    if spellTrap.Position = FaceDown && card.canActivate gs then Activate card.id
                ])

        let fromFieldZone =
            zones.FieldZone
            |> Option.toList
            |> List.collect (fun fieldSpell ->
                let card = fieldSpell.Card

                [
                    if fieldSpell.Position = FaceDown && card.canActivate gs then Activate card.id
                ])

        let fromField =
            zones.MonsterZones
            |> List.choose id
            |> List.collect (fun fieldMonster ->
                let card = fieldMonster.Card

                [
                    if PositionEligibility.canFlipSummon gs card.id then FlipSummon card.id
                    if PositionEligibility.canChangePosition gs card.id then ChangePosition card.id
                ])

        fromHand @ fromField @ fromSpellTrapField @ fromFieldZone

    let private enumerateAttackTargets (state: DuelState) (card: Card) : GameAction list =
        let gs = DuelStateAccess.toGameState state

        if not (card.canAttack gs) then
            []
        else
            let opponent = opponentOf (DuelStateAccess.playerTurn state)
            let opponentZones = (DuelStateAccess.zones state).[opponent]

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

    let private aggregateBattlePhaseActions (state: DuelState) : GameAction list =
        let zones = getPlayerTurnZones state

        zones.MonsterZones
        |> List.choose id
        |> List.collect (fun fieldMonster ->
            enumerateAttackTargets state fieldMonster.Card)

    let private battleHooks: BattlePipeline.Hooks = {
        FoldEvents = eventResolver.FoldEvents
        ReplayDeferredBattleFlip = eventResolver.ReplayDeferredBattleFlip
        CheckLifePointGameOver = checkLifePointGameOver
    }

    let private runDamageTimingPipeline (state: DuelState) attackerId target timing =
        DuelStateAccess.withGameState state (fun gs ->
            BattlePipeline.runDamageTimingPipeline battleHooks gs attackerId target timing)

    let private tryResumeBattleDamage (state: DuelState) =
        DuelStateAccess.withGameState state (fun gs ->
            BattlePipeline.tryResumeBattleDamage battleHooks gs)

    let private findDefender (state: GameState) defenderCardId =
        BattlePipeline.findDefender state defenderCardId

    let rec private handleCardApplyResult
        (sourceCardId: CardId)
        (state: DuelState)
        (afterIdle: AfterIdle)
        (result: Result<ActionResolution, GameError>)
        : Result<DuelState, GameError> =
        result
        |> Result.map (function
            | ActionResolution.AwaitingInput (choices, continueWith) ->
                DuelStateAccess.withGameState state (fun gs ->
                    { gs with
                        PendingResolution =
                            Some (
                                CardInput (
                                    sourceCardId,
                                    choices,
                                    fun action ->
                                        continueWith action
                                        |> Result.bind (fun resolution ->
                                            handleCardApplyResult sourceCardId state afterIdle (Ok resolution))
                                        |> Result.map DuelStateAccess.toGameState
                                )
                            ) })
            | ActionResolution.Resolvable resolve ->
                let stateAfterContinue =
                    match DuelStateAccess.pendingResolution state with
                    | Some (FastActionWindow _) -> state
                    | Some (CardInput _)
                    | None ->
                        DuelStateAccess.withGameState state (fun gs ->
                            { gs with PendingResolution = None })

                if ChainController.isFaceUpSpellOrTrap (DuelStateAccess.toGameState stateAfterContinue) sourceCardId then
                    let cleared =
                        DuelStateAccess.withGameState stateAfterContinue (fun gs ->
                            { gs with PendingResolution = None })

                    let registered =
                        fromGameState cleared (
                            ChainController.registerActivation (DuelStateAccess.toGameState cleared) sourceCardId resolve)

                    let afterDeclare =
                        fromGameState registered (ChainController.afterChainLinkDeclared (DuelStateAccess.toGameState registered))

                    match tryResumeBattleDamage afterDeclare with
                    | stateAfter when (DuelStateAccess.pendingResolution stateAfter).IsSome -> stateAfter
                    | stateAfter -> stateAfter
                else
                    let events = resolve (DuelStateAccess.toGameState stateAfterContinue)

                    match foldEvents stateAfterContinue events |> tryResumeBattleDamage with
                    | stateAfterEvents when (DuelStateAccess.pendingResolution stateAfterEvents).IsSome -> stateAfterEvents
                    | stateAfterEvents ->
                        let idle =
                            DuelStateAccess.withGameState stateAfterEvents (fun gs ->
                                { gs with PendingResolution = None })

                        match afterIdle with
                        | OpenOpportunityWindow when (DuelStateAccess.chain idle).IsEmpty && (DuelStateAccess.gameOver idle).IsNone ->
                            ChainController.openOpportunityWindow (DuelStateAccess.toGameState idle) None
                            |> fun gs -> fromGameState idle gs
                        | OpenOpportunityWindow
                        | RemainIdle -> idle)

    let private resolveAttack
        (state: DuelState)
        (attackerCardId: CardId)
        (target: AttackTarget)
        : Result<DuelState, GameError> =
        let gs = DuelStateAccess.toGameState state

        if DuelStateAccess.phase state <> BattlePhase BattleStep.Battle then
            Error (ActionNotAvailable (Attack (attackerCardId, target)))
        else
            match GameQueriesImpl.findFieldMonsterByCardId state attackerCardId with
            | None -> Error (CardNotOnField attackerCardId)
            | Some (player, _, attacker) when player <> DuelStateAccess.playerTurn state ->
                Error (CardNotOnField attackerCardId)
            | Some (_, _, attacker) ->
                if attacker.Position <> FaceUpAttack then
                    Error (AttackerNotInAttackPosition attackerCardId)
                elif attacker.AttackedOnTurn = Some (DuelStateAccess.turnNumber state) then
                    Error (MonsterAlreadyAttacked attackerCardId)
                elif not (attacker.Card.canAttack gs) then
                    Error (ActionNotAvailable (Attack (attackerCardId, target)))
                else
                    match target with
                    | Direct when opponentHasMonsters state -> Error DirectAttackNotAllowed
                    | AttackTarget.Monster defenderCardId ->
                        match findDefender gs defenderCardId with
                        | Error e -> Error e
                        | Ok _ -> Ok (runDamageTimingPipeline state attacker.Card.id target DamageTiming.Start)
                    | Direct -> Ok (runDamageTimingPipeline state attacker.Card.id target DamageTiming.Start)

    let private bindCardPool (cards: Card list) : Map<CardId, Card> =
        cards |> List.fold (fun pool card -> Map.add card.id card pool) Map.empty

    let private requireBoundCard (cardPool: Map<CardId, Card>) (cardData: CardData) : Result<Card, SetupError> =
        match Map.tryFind cardData.id cardPool with
        | Some card -> Ok card
        | None -> Error (MissingCardEffects cardData.id)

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

    let private rebindFieldMonster
        (cardPool: Map<CardId, Card>)
        (fieldMonster: Board.FieldMonster)
        : Result<FieldMonster, SetupError> =
        requireBoundCard cardPool fieldMonster.Card
        |> Result.map (fun card ->
            {
                Card = card
                Position = fieldMonster.Position
                SummonedOnTurn = fieldMonster.SummonedOnTurn
                PositionChangedOnTurn = fieldMonster.PositionChangedOnTurn
                AttackedOnTurn = fieldMonster.AttackedOnTurn
                Modifications = fieldMonster.Modifications
            })

    let private rebindFieldSpellTrap
        (cardPool: Map<CardId, Card>)
        (fieldSpellTrap: Board.FieldSpellTrap)
        : Result<FieldSpellTrap, SetupError> =
        requireBoundCard cardPool fieldSpellTrap.Card
        |> Result.map (fun card ->
            {
                Card = card
                Position = fieldSpellTrap.Position
                SetOnTurn = fieldSpellTrap.SetOnTurn
                EquippedTo = fieldSpellTrap.EquippedTo
                ActivatedOnTurn = fieldSpellTrap.ActivatedOnTurn
            })

    let private rebindPlayerZones
        (cardPool: Map<CardId, Card>)
        (zones: Board.PlayerZones)
        : Result<PlayerZones, SetupError> =
        let deck = zones.Deck |> List.map (requireBoundCard cardPool) |> traverseResultList
        let hand = zones.Hand |> List.map (requireBoundCard cardPool) |> traverseResultList
        let graveyard = zones.Graveyard |> List.map (requireBoundCard cardPool) |> traverseResultList

        let monsterZones =
            zones.MonsterZones
            |> List.map (function
                | Some monster -> rebindFieldMonster cardPool monster |> Result.map Some
                | None -> Ok None)
            |> traverseResultList

        let spellTrapZones =
            zones.SpellTrapZones
            |> List.map (function
                | Some spellTrap -> rebindFieldSpellTrap cardPool spellTrap |> Result.map Some
                | None -> Ok None)
            |> traverseResultList

        let fieldZone =
            match zones.FieldZone with
            | Some fieldSpell -> rebindFieldSpellTrap cardPool fieldSpell |> Result.map Some
            | None -> Ok None

        match deck, hand, graveyard, monsterZones, spellTrapZones, fieldZone with
        | Ok reboundDeck, Ok reboundHand, Ok reboundGraveyard, Ok reboundMonsters, Ok reboundSpellTraps, Ok reboundFieldZone ->
            Ok
                {
                    Deck = reboundDeck
                    Hand = reboundHand
                    MonsterZones = reboundMonsters
                    SpellTrapZones = reboundSpellTraps
                    FieldZone = reboundFieldZone
                    Graveyard = reboundGraveyard
                    NormalSummonOnTurn = zones.NormalSummonOnTurn
                }
        | Error error, _, _, _, _, _
        | _, Error error, _, _, _, _
        | _, _, Error error, _, _, _
        | _, _, _, Error error, _, _
        | _, _, _, _, Error error, _
        | _, _, _, _, _, Error error -> Error error

    let private rebindAdditionalVisibility
        (cardPool: Map<CardId, Card>)
        (visibility: Board.AdditionalVisibility)
        : Result<AdditionalVisibility, SetupError> =
        requireBoundCard cardPool visibility.card
        |> Result.map (fun card ->
            {
                card = card
                scope = visibility.scope
            })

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
                let p1Shuffled = Shuffle.shuffle rng (player1Deck |> List.map id)
                let p2Shuffled = Shuffle.shuffle rng (player2Deck |> List.map id)
                let p1Hand, p1Rest = List.splitAt openingHandSize p1Shuffled
                let p2Hand, p2Rest = List.splitAt openingHandSize p2Shuffled

                let zones =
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

                let board =
                    Board.create
                        firstPlayer
                        1
                        DrawPhase
                        (CardDataProjection.ofZones zones)
                        initialLifePoints

                let initialState = DuelStateAccess.createInitial board zones firstPlayer []

                Ok (advanceToMainPhase1 initialState)

    let createOnGoingGame
        (_rng: System.Random)
        (player1Cards: Card list)
        (player2Cards: Card list)
        (state: DuelState)
        : Result<DuelState, SetupError> =
        let cardPool =
            bindCardPool player1Cards
            |> Map.fold (fun pool cardId card -> Map.add cardId card pool) (bindCardPool player2Cards)

        let reboundZones =
            state.Board.Zones
            |> Map.toList
            |> List.map (fun (player, zones) ->
                rebindPlayerZones cardPool zones
                |> Result.map (fun reboundPlayerZones -> player, reboundPlayerZones))
            |> traverseResultList
            |> Result.map Map.ofList

        let reboundVisibility =
            state.Board.AdditionalVisibility
            |> List.map (rebindAdditionalVisibility cardPool)
            |> traverseResultList

        match reboundZones, reboundVisibility with
        | Ok zones, Ok additionalVisibility ->
            Ok
                {
                    state with
                        Zones = zones
                        AdditionalVisibility = additionalVisibility
                }
        | Error error, _
        | _, Error error -> Error error

    let private canPerformMainPhaseAction (state: DuelState) =
        GameQueriesImpl.isMainPhase state

    let private mainPhaseActions (state: DuelState) : GameAction list =
        aggregateMainPhaseActions state

    let private mainPhase1TransitionActions (state: DuelState) : GameAction list =
        if DuelStateAccess.turnNumber state = 1 then
            [ ChangePhase EndPhase ]
        else
            [ ChangePhase (BattlePhase BattleStep.Battle); ChangePhase EndPhase ]

    let private battlePhaseTransitionActions =
        [ ChangePhase MainPhase2; ChangePhase EndPhase ]

    let private battlePhaseActions (state: DuelState) : GameAction list =
        match DuelStateAccess.phase state with
        | BattlePhase BattleStep.Battle ->
            aggregateBattlePhaseActions state
            |> List.append battlePhaseTransitionActions
        | _ -> []

    let actions (state: DuelState) : GameAction list =
        match DuelStateAccess.gameOver state with
        | Some _ -> []
        | None ->
            match DuelStateAccess.pendingResolution state with
            | Some (CardInput (_, choices, _)) -> choices
            | Some (FastActionWindow (choices, _, _)) -> choices
            | None ->
                match DuelStateAccess.phase state with
                | MainPhase1 ->
                    mainPhaseActions state
                    |> List.append (mainPhase1TransitionActions state)
                | MainPhase2 ->
                    mainPhaseActions state
                    |> List.append [ ChangePhase EndPhase ]
                | BattlePhase BattleStep.Battle -> battlePhaseActions state
                | BattlePhase _ -> []
                | DrawPhase | StandbyPhase | EndPhase -> []

    let private applyActivate (state: DuelState) (cardId: CardId) : Result<DuelState, GameError> =
        let gs = DuelStateAccess.toGameState state
        let zonesMap = DuelStateAccess.zones state

        match GameQueriesImpl.findCardLocation state cardId with
        | InHand player when player = DuelStateAccess.playerTurn state ->
            let zones = zonesMap.[player]

            match zones.Hand |> List.tryFind (fun card -> card.id = cardId) with
            | None -> Error (CardNotInHand cardId)
            | Some handCard ->
                if not (handCard.canActivate gs) then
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
                if not (fieldCard.canActivate gs) then
                    Error (CannotActivate cardId)
                else
                    match activateFromFieldEvents state fieldCard player zone with
                    | Error error -> Error error
                    | Ok events ->
                        let afterReset =
                            fromGameState state (ChainController.resetPassStreak (DuelStateAccess.toGameState state))
                        handleCardApplyResult fieldCard.id afterReset RemainIdle (
                            Ok (ActionResolution.Resolvable (fun _ -> events))
                        )
        | InHand _ -> Error (CardNotOnField cardId)
        | _ -> Error (CardNotOnField cardId)

    let apply (state: DuelState) (action: GameAction) : Result<DuelState, GameError> =
        if (DuelStateAccess.gameOver state).IsSome then
            Error GameIsOver
        else
            match DuelStateAccess.pendingResolution state with
            | Some (CardInput (_sourceCardId, choices, continueWith)) ->
                if not (List.contains action choices) then
                    match action with
                    | SelectTarget target -> Error (InvalidSelectTarget target)
                    | _ -> Error (ActionNotAvailable action)
                else
                    continueWith action
                    |> Result.map (fun stateAfterInputGs ->
                        let stateAfterInput = DuelStateAccess.withGameState state (fun _ -> stateAfterInputGs)

                        let afterLifo =
                            if
                                (DuelStateAccess.gameOver stateAfterInput).IsNone
                                && (DuelStateAccess.pendingResolution stateAfterInput).IsNone
                                && not (DuelStateAccess.chain stateAfterInput).IsEmpty
                            then
                                ChainController.resolveLIFO (fun gs events -> foldEventsForChain state gs events) (DuelStateAccess.toGameState stateAfterInput)
                                |> fun gs -> fromGameState stateAfterInput gs
                            else
                                stateAfterInput

                        tryResumeBattleDamage afterLifo)
            | Some (FastActionWindow (choices, _, _)) ->
                if not (List.contains action choices) then
                    Error (ActionNotAvailable action)
                else
                    match action with
                    | Pass ->
                        Ok (
                            ChainController.handlePass (fun gs events -> foldEventsForChain state gs events) (DuelStateAccess.toGameState state)
                            |> fun gs -> fromGameState state gs)
                    | Activate cardId ->
                        let afterReset =
                            fromGameState state (ChainController.resetPassStreak (DuelStateAccess.toGameState state))
                        applyActivate afterReset cardId
                    | _ -> Error (ActionNotAvailable action)
            | None ->
                let gs = DuelStateAccess.toGameState state

                match action with
                | NormalSummon handCardId ->
                    if not (canPerformMainPhaseAction state) then
                        Error (ActionNotAvailable action)
                    else
                        let zones = getPlayerTurnZones state

                        match zones.Hand |> List.tryFind (fun card -> card.id = handCardId) with
                        | None -> Error (CardNotInHand handCardId)
                        | Some handCard ->
                            match SummonPipeline.declareNormalSummon gs handCard with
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
                                match SummonPipeline.declareNormalSet gs handCard with
                                | Error e -> Error e
                                | Ok resolution ->
                                    handleCardApplyResult handCard.id state OpenOpportunityWindow (Ok resolution)
                            | CardInfo.Spell _ ->
                                if not (handCard.canSet gs) then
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
                                if not (handCard.canSet gs) then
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
                        | Some (player, _, _) when player <> DuelStateAccess.playerTurn state ->
                            Error (CardNotOnField cardId)
                        | Some (_, _, fieldMonster) ->
                            PositionEligibility.validateFlipSummon gs fieldMonster.Card.id
                            |> handleCardApplyResult fieldMonster.Card.id state OpenOpportunityWindow
                | ChangePosition cardId ->
                    if not (canPerformMainPhaseAction state) then
                        Error (ActionNotAvailable action)
                    else
                        match GameQueriesImpl.findFieldMonsterByCardId state cardId with
                        | None -> Error (CardNotOnField cardId)
                        | Some (player, _, _) when player <> DuelStateAccess.playerTurn state ->
                            Error (CardNotOnField cardId)
                        | Some (_, _, fieldMonster) ->
                            match PositionEligibility.validateChangePosition gs fieldMonster.Card.id with
                            | Error e -> Error e
                            | Ok resolution ->
                                handleCardApplyResult fieldMonster.Card.id state OpenOpportunityWindow (Ok resolution)
                | ChangePhase (BattlePhase BattleStep.Battle) ->
                    match DuelStateAccess.phase state with
                    | MainPhase1 when DuelStateAccess.turnNumber state = 1 -> Error BattlePhaseNotAllowedOnTurnOne
                    | MainPhase1 ->
                        Ok (
                            ChainController.openOpportunityWindow (DuelStateAccess.toGameState state) (Some (fun s ->
                                eventResolver.ResolveEvent s (PhaseChanged (BattlePhase BattleStep.Battle))))
                            |> fun gs -> fromGameState state gs)
                    | _ -> Error (ActionNotAvailable action)
                | ChangePhase MainPhase2 ->
                    match DuelStateAccess.phase state with
                    | BattlePhase BattleStep.Battle ->
                        Ok (
                            ChainController.openOpportunityWindow (DuelStateAccess.toGameState state) (Some (fun s ->
                                eventResolver.ResolveEvent s (PhaseChanged MainPhase2)))
                            |> fun gs -> fromGameState state gs)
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

                    match DuelStateAccess.phase state with
                    | MainPhase1 | MainPhase2 | BattlePhase BattleStep.Battle ->
                        Ok (
                            ChainController.openOpportunityWindow (DuelStateAccess.toGameState state) (Some applyEndTurn)
                            |> fun gs -> fromGameState state gs)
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
                            if not (handCard.canSpecialSummon gs) then
                                Error (ActionNotAvailable action)
                            else
                                SummonPipeline.declareSpecialSummon gs handCard
                                |> handleCardApplyResult handCard.id state RemainIdle
                | SelectSummonPosition _ ->
                    Error (ActionNotAvailable action)
                | Pass ->
                    Error (ActionNotAvailable Pass)

    let applyEvents (state: DuelState) (events: Events) : DuelState =
        foldEvents state events
