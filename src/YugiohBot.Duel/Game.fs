namespace YugiohBot.Duel

module internal Game =

    open YugiohBot.Duel

    let private openingHandSize = 5
    let private startingLifePoints = 8000
    let private monsterZoneCount = 5
    let private emptyMonsterZones = List.init monsterZoneCount (fun _ -> None)
    let private initialLifePoints =
        Map.ofList [ Player1, startingLifePoints; Player2, startingLifePoints ]

    let private opponentOf = function
        | Player1 -> Player2
        | Player2 -> Player1

    let private shouldSkipDraw (state: GameState) =
        state.TurnNumber = 1

    let private drawOneCard (state: GameState) : GameState =
        let activePlayer = state.ActivePlayer
        let zones = state.Zones.[activePlayer]

        match zones.Deck with
        | [] ->
            { state with GameOver = Some (opponentOf activePlayer, DeckOut activePlayer) }
        | card :: restDeck ->
            let updatedZones = { zones with Deck = restDeck; Hand = card :: zones.Hand }

            { state with Zones = state.Zones |> Map.add activePlayer updatedZones }

    let private advanceToMainPhase1 (state: GameState) : GameState =
        if state.GameOver.IsSome then
            state
        elif shouldSkipDraw state then
            { state with Phase = MainPhase1 }
        else
            let afterDraw = drawOneCard state

            if afterDraw.GameOver.IsSome then
                afterDraw
            else
                { afterDraw with Phase = MainPhase1 }

    let private isValidZoneIndex zoneIndex =
        zoneIndex >= 0 && zoneIndex < monsterZoneCount

    let private getActiveZones (state: GameState) =
        state.Zones.[state.ActivePlayer]

    let private canNormalSummonOrSet (state: GameState) =
        getActiveZones(state).NormalSummonOnTurn <> Some state.TurnNumber

    let private emptyZoneIndices (zones: PlayerZones) =
        zones.MonsterZones
        |> List.mapi (fun i zone -> if zone.IsNone then Some i else None)
        |> List.choose id

    let private monsterCardsInHand (zones: PlayerZones) =
        zones.Hand
        |> List.filter (function
            { info = CardInfo.Monster _ } -> true
            | _ -> false)

    let private validateSummonOrSet
        (state: GameState)
        (handCardId: CardId)
        (zoneIndex: int)
        : Result<Card * PlayerZones, GameError> =
        if not (canNormalSummonOrSet state) then
            Error NormalSummonAlreadyUsed
        elif not (isValidZoneIndex zoneIndex) then
            Error (InvalidZoneIndex zoneIndex)
        else
            let zones = getActiveZones state

            match zones.MonsterZones.[zoneIndex] with
            | Some _ -> Error (ZoneOccupied zoneIndex)
            | None ->
                match zones.Hand |> List.tryFind (fun card -> card.id = handCardId) with
                | None -> Error (CardNotInHand handCardId)
                | Some card ->
                    match card.info with
                    | CardInfo.Monster _ -> Ok (card, zones)
                    | _ -> Error (NotAMonster handCardId)

    let private placeMonsterInZone
        (state: GameState)
        (zones: PlayerZones)
        (card: Card)
        (zoneIndex: int)
        (position: Position)
        : GameState =
        let fieldMonster = {
            Card = card
            Position = position
            SummonedOnTurn = state.TurnNumber
            PositionChangedOnTurn = None
            AttackedOnTurn = None
        }

        let updatedMonsterZones =
            zones.MonsterZones |> List.mapi (fun i existing -> if i = zoneIndex then Some fieldMonster else existing)

        let updatedZones = {
            zones with
                Hand = zones.Hand |> List.filter (fun c -> c.id <> card.id)
                MonsterZones = updatedMonsterZones
                NormalSummonOnTurn = Some state.TurnNumber
        }

        { state with Zones = state.Zones |> Map.add state.ActivePlayer updatedZones }

    let private applyNormalSummon (state: GameState) (handCardId: CardId) (zoneIndex: int) : Result<GameState, GameError> =
        validateSummonOrSet state handCardId zoneIndex
        |> Result.map (fun (card, zones) -> placeMonsterInZone state zones card zoneIndex FaceUpAttack)

    let private applySetMonster (state: GameState) (handCardId: CardId) (zoneIndex: int) : Result<GameState, GameError> =
        validateSummonOrSet state handCardId zoneIndex
        |> Result.map (fun (card, zones) -> placeMonsterInZone state zones card zoneIndex FaceDownDefense)

    let private canChangeMonsterPosition (state: GameState) (monster: FieldMonster) =
        monster.SummonedOnTurn <> state.TurnNumber
        && monster.PositionChangedOnTurn <> Some state.TurnNumber

    let private validateMonsterInZone (state: GameState) (zoneIndex: int) : Result<FieldMonster * PlayerZones, GameError> =
        if not (isValidZoneIndex zoneIndex) then
            Error (InvalidZoneIndex zoneIndex)
        else
            let zones = getActiveZones state

            match zones.MonsterZones.[zoneIndex] with
            | None -> Error (ZoneEmpty zoneIndex)
            | Some monster ->
                if monster.SummonedOnTurn = state.TurnNumber then
                    Error (MonsterSummonedThisTurn zoneIndex)
                elif monster.PositionChangedOnTurn = Some state.TurnNumber then
                    Error (PositionAlreadyChanged zoneIndex)
                else
                    Ok (monster, zones)

    let private updateMonsterInZone
        (state: GameState)
        (player: PlayerId)
        (zones: PlayerZones)
        (zoneIndex: int)
        (monster: FieldMonster)
        : GameState =
        let updatedMonsterZones =
            zones.MonsterZones |> List.mapi (fun i existing -> if i = zoneIndex then Some monster else existing)

        let updatedZones = { zones with MonsterZones = updatedMonsterZones }

        { state with Zones = state.Zones |> Map.add player updatedZones }

    let private applyFlipMonster (state: GameState) (zoneIndex: int) : Result<GameState, GameError> =
        validateMonsterInZone state zoneIndex
        |> Result.bind (fun (monster, zones) ->
            match monster.Position with
            | FaceDownDefense ->
                let updatedMonster = {
                    monster with
                        Position = FaceUpAttack
                        PositionChangedOnTurn = Some state.TurnNumber
                }

                Ok (updateMonsterInZone state state.ActivePlayer zones zoneIndex updatedMonster)
            | _ -> Error (InvalidPositionForFlip zoneIndex))

    let private applyChangePosition (state: GameState) (zoneIndex: int) : Result<GameState, GameError> =
        validateMonsterInZone state zoneIndex
        |> Result.bind (fun (monster, zones) ->
            match monster.Position with
            | FaceUpAttack ->
                let updatedMonster = {
                    monster with
                        Position = FaceUpDefense
                        PositionChangedOnTurn = Some state.TurnNumber
                }

                Ok (updateMonsterInZone state state.ActivePlayer zones zoneIndex updatedMonster)
            | FaceUpDefense ->
                let updatedMonster = {
                    monster with
                        Position = FaceUpAttack
                        PositionChangedOnTurn = Some state.TurnNumber
                }

                Ok (updateMonsterInZone state state.ActivePlayer zones zoneIndex updatedMonster)
            | FaceDownDefense -> Error (InvalidPositionForChange zoneIndex))

    let private getMonsterStats (monster: FieldMonster) =
        match monster.Card.info with
        | CardInfo.Monster (_, attack, defense, _) -> attack, defense
        | _ -> 0, 0

    let private destroyMonster (state: GameState) (player: PlayerId) (zoneIndex: int) : GameState =
        let zones = state.Zones.[player]

        match zones.MonsterZones.[zoneIndex] with
        | None -> state
        | Some monster ->
            let updatedMonsterZones =
                zones.MonsterZones
                |> List.mapi (fun i existing -> if i = zoneIndex then None else existing)

            let updatedZones = {
                zones with
                    MonsterZones = updatedMonsterZones
                    Graveyard = monster.Card :: zones.Graveyard
            }

            { state with Zones = state.Zones |> Map.add player updatedZones }

    let private applyLifePointDamage (state: GameState) (player: PlayerId) (amount: int) : GameState =
        let current = state.LifePoints.[player]
        { state with LifePoints = state.LifePoints |> Map.add player (current - amount) }

    let private setAttackedOnTurn (state: GameState) (zoneIndex: int) : GameState =
        let zones = getActiveZones state

        match zones.MonsterZones.[zoneIndex] with
        | None -> state
        | Some monster ->
            let updated = { monster with AttackedOnTurn = Some state.TurnNumber }
            updateMonsterInZone state state.ActivePlayer zones zoneIndex updated

    let private opponentHasMonsters (state: GameState) =
        let opponent = opponentOf state.ActivePlayer
        state.Zones.[opponent].MonsterZones |> List.exists Option.isSome

    let private checkLifePointGameOver (state: GameState) : GameState =
        state.LifePoints
        |> Map.toList
        |> List.tryFind (fun (_, lp) -> lp <= 0)
        |> function
            | None -> state
            | Some (loser, _) ->
                let winner = opponentOf loser
                { state with GameOver = Some (winner, LifePointsDepleted loser) }

    let private resolveAtkVsAtk
        (state: GameState)
        (attackerZone: int)
        (defenderPlayer: PlayerId)
        (defenderZone: int)
        (atkA: int)
        (atkD: int)
        : GameState =
        let afterMark = setAttackedOnTurn state attackerZone

        if atkA > atkD then
            afterMark
            |> fun s -> destroyMonster s defenderPlayer defenderZone
            |> fun s -> applyLifePointDamage s defenderPlayer (atkA - atkD)
        elif atkA < atkD then
            afterMark
            |> fun s -> destroyMonster s s.ActivePlayer attackerZone
            |> fun s -> applyLifePointDamage s s.ActivePlayer (atkD - atkA)
        else
            afterMark
            |> fun s -> destroyMonster s defenderPlayer defenderZone
            |> fun s -> destroyMonster s s.ActivePlayer attackerZone

    let private resolveAtkVsDef
        (state: GameState)
        (attackerZone: int)
        (defenderPlayer: PlayerId)
        (defenderZone: int)
        (atkA: int)
        (defD: int)
        : GameState =
        let afterMark = setAttackedOnTurn state attackerZone

        if atkA > defD then
            destroyMonster afterMark defenderPlayer defenderZone
        else
            applyLifePointDamage afterMark state.ActivePlayer (defD - atkA)

    let private resolveDirectAttack (state: GameState) (attackerZone: int) (atkA: int) : GameState =
        let opponent = opponentOf state.ActivePlayer

        state
        |> fun s -> setAttackedOnTurn s attackerZone
        |> fun s -> applyLifePointDamage s opponent atkA

    let private applyAttack (state: GameState) (attackerZone: int) (target: AttackTarget) : Result<GameState, GameError> =
        if state.Phase <> BattlePhase then
            Error (ActionNotAvailable (Attack (attackerZone, target)))
        elif not (isValidZoneIndex attackerZone) then
            Error (InvalidZoneIndex attackerZone)
        else
            let activeZones = getActiveZones state

            match activeZones.MonsterZones.[attackerZone] with
            | None -> Error (ZoneEmpty attackerZone)
            | Some attacker when attacker.Position <> FaceUpAttack ->
                Error (AttackerNotInAttackPosition attackerZone)
            | Some attacker when attacker.AttackedOnTurn = Some state.TurnNumber ->
                Error (MonsterAlreadyAttacked attackerZone)
            | Some attacker ->
                let atkA, _ = getMonsterStats attacker
                let defenderPlayer = opponentOf state.ActivePlayer
                let defenderZones = state.Zones.[defenderPlayer]

                match target with
                | Direct ->
                    if opponentHasMonsters state then
                        Error DirectAttackNotAllowed
                    else
                        Ok (checkLifePointGameOver (resolveDirectAttack state attackerZone atkA))
                | AttackTarget.Monster defenderZone ->
                    if not (isValidZoneIndex defenderZone) then
                        Error (InvalidZoneIndex defenderZone)
                    else
                        match defenderZones.MonsterZones.[defenderZone] with
                        | None -> Error (DefenderZoneEmpty defenderZone)
                        | Some defender ->
                            let result =
                                match defender.Position with
                                | FaceUpAttack ->
                                    let atkD, _ = getMonsterStats defender
                                    resolveAtkVsAtk state attackerZone defenderPlayer defenderZone atkA atkD
                                | FaceUpDefense ->
                                    let _, defD = getMonsterStats defender
                                    resolveAtkVsDef state attackerZone defenderPlayer defenderZone atkA defD
                                | FaceDownDefense ->
                                    let flipped = { defender with Position = FaceUpDefense }
                                    let flippedState = updateMonsterInZone state defenderPlayer defenderZones defenderZone flipped
                                    let _, defD = getMonsterStats flipped
                                    resolveAtkVsDef flippedState attackerZone defenderPlayer defenderZone atkA defD

                            Ok (checkLifePointGameOver result)

    let private canAttack (state: GameState) (monster: FieldMonster) =
        monster.Position = FaceUpAttack
        && monster.AttackedOnTurn <> Some state.TurnNumber

    let private enumerateAttackActions (state: GameState) : GameAction list =
        let activePlayer = state.ActivePlayer
        let opponent = opponentOf activePlayer
        let activeZones = state.Zones.[activePlayer]
        let opponentZones = state.Zones.[opponent]
        let opponentMonsterZones =
            opponentZones.MonsterZones
            |> List.mapi (fun i m -> if m.IsSome then Some i else None)
            |> List.choose id
        let allOpponentEmpty = List.isEmpty opponentMonsterZones

        activeZones.MonsterZones
        |> List.mapi (fun attackerZone monsterOpt ->
            match monsterOpt with
            | Some monster when canAttack state monster ->
                let monsterTargets =
                    opponentMonsterZones
                    |> List.map (fun defenderZone -> Attack (attackerZone, AttackTarget.Monster defenderZone))

                let directTarget =
                    if allOpponentEmpty then [ Attack (attackerZone, Direct) ] else []

                monsterTargets @ directTarget
            | _ -> [])
        |> List.collect id

    let private enumerateSummonActions (state: GameState) : GameAction list =
        if not (canNormalSummonOrSet state) then
            []
        else
            let zones = getActiveZones state
            let emptyZones = emptyZoneIndices zones

            monsterCardsInHand zones
            |> List.collect (fun card ->
                emptyZones
                |> List.collect (fun zoneIndex ->
                    [ NormalSummon (card.id, zoneIndex); SetMonster (card.id, zoneIndex) ]))

    let private enumeratePositionActions (state: GameState) : GameAction list =
        getActiveZones state
        |> fun zones ->
            zones.MonsterZones
            |> List.mapi (fun zoneIndex monsterOpt ->
                match monsterOpt with
                | None -> []
                | Some monster when canChangeMonsterPosition state monster ->
                    match monster.Position with
                    | FaceDownDefense -> [ FlipMonster zoneIndex ]
                    | FaceUpAttack | FaceUpDefense -> [ ChangePosition zoneIndex ]
                | Some _ -> [])
            |> List.collect id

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

                let initialState = {
                    ActivePlayer = firstPlayer
                    TurnNumber = 1
                    Phase = DrawPhase
                    Zones =
                        Map.ofList [
                            Player1,
                                { Deck = p1Rest
                                  Hand = p1Hand
                                  MonsterZones = emptyMonsterZones
                                  Graveyard = []
                                  NormalSummonOnTurn = None }
                            Player2,
                                { Deck = p2Rest
                                  Hand = p2Hand
                                  MonsterZones = emptyMonsterZones
                                  Graveyard = []
                                  NormalSummonOnTurn = None }
                        ]
                    LifePoints = initialLifePoints
                    GameOver = None
                }

                Ok (advanceToMainPhase1 initialState)

    let private isMainPhase (phase: Phase) =
        phase = MainPhase1 || phase = MainPhase2

    let private mainPhaseActions (state: GameState) : GameAction list =
        enumerateSummonActions state
        |> List.append (enumeratePositionActions state)

    let private mainPhase1TransitionActions (state: GameState) : GameAction list =
        if state.TurnNumber = 1 then
            [ EnterEndPhase ]
        else
            [ EnterBattlePhase; EnterEndPhase ]

    let private battlePhaseTransitionActions = [ EnterMainPhase2; EnterEndPhase ]

    let private battlePhaseActions (state: GameState) : GameAction list =
        enumerateAttackActions state
        |> List.append battlePhaseTransitionActions

    let actions (state: GameState) : GameAction list =
        match state.GameOver with
        | Some _ -> []
        | None ->
            match state.Phase with
            | MainPhase1 ->
                mainPhaseActions state
                |> List.append (mainPhase1TransitionActions state)
            | MainPhase2 ->
                mainPhaseActions state
                |> List.append [ EnterEndPhase ]
            | BattlePhase -> battlePhaseActions state
            | DrawPhase | StandbyPhase | EndPhase -> []

    let apply (state: GameState) (action: GameAction) : Result<GameState, GameError> =
        if state.GameOver.IsSome then
            Error GameIsOver
        else
            match action with
            | EnterEndPhase ->
                match state.Phase with
                | MainPhase1 | BattlePhase | MainPhase2 ->
                    let nextState =
                        { state with
                            ActivePlayer = opponentOf state.ActivePlayer
                            TurnNumber = state.TurnNumber + 1 }

                    Ok (advanceToMainPhase1 nextState)
                | _ -> Error (ActionNotAvailable action)
            | NormalSummon (handCardId, zoneIndex) ->
                if not (isMainPhase state.Phase) then
                    Error (ActionNotAvailable action)
                else
                    applyNormalSummon state handCardId zoneIndex
            | SetMonster (handCardId, zoneIndex) ->
                if not (isMainPhase state.Phase) then
                    Error (ActionNotAvailable action)
                else
                    applySetMonster state handCardId zoneIndex
            | FlipMonster zoneIndex ->
                if not (isMainPhase state.Phase) then
                    Error (ActionNotAvailable action)
                else
                    applyFlipMonster state zoneIndex
            | ChangePosition zoneIndex ->
                if not (isMainPhase state.Phase) then
                    Error (ActionNotAvailable action)
                else
                    applyChangePosition state zoneIndex
            | EnterBattlePhase ->
                match state.Phase with
                | MainPhase1 when state.TurnNumber = 1 -> Error BattlePhaseNotAllowedOnTurnOne
                | MainPhase1 -> Ok { state with Phase = BattlePhase }
                | _ -> Error (ActionNotAvailable action)
            | EnterMainPhase2 ->
                match state.Phase with
                | BattlePhase -> Ok { state with Phase = MainPhase2 }
                | _ -> Error (ActionNotAvailable action)
            | Attack (attackerZone, target) ->
                applyAttack state attackerZone target
