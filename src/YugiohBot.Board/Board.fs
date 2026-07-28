namespace YugiohBot.Board

module Board =
    type AdditionalVisibility = {
        card: CardData
        scope: VisibilityScope
    }

    type FieldSpellTrap = {
        Card: CardData
        Position: SpellTrapPosition
        SetOnTurn: int option
        EquippedTo: CardId option
        ActivatedOnTurn: int option
    }

    type FieldMonster = {
        Card: CardData
        Position: Position
        SummonedOnTurn: int
        PositionChangedOnTurn: int option
        AttackedOnTurn: int option
        Modifications: Modification list
    }

    type PlayerZones = {
        Deck: CardData list
        Hand: CardData list
        MonsterZones: FieldMonster option list
        SpellTrapZones: FieldSpellTrap option list
        FieldZone: FieldSpellTrap option
        Graveyard: CardData list
        NormalSummonOnTurn: int option
    }

    type BoardState = {
        PlayerTurn: PlayerId
        TurnNumber: int
        Phase: Phase
        Zones: Map<PlayerId, PlayerZones>
        LifePoints: Map<PlayerId, int>
        GameOver: (PlayerId * GameEndReason) option
        Chain: CardId list
        AdditionalVisibility: AdditionalVisibility list
    }

    type BoardError =
        | CardNotInHand of cardId: CardId * player: PlayerId
        | CardNotOnField of cardId: CardId
        | InvalidZoneKind of zone: FieldZone
        | ZoneOccupied of zone: FieldZone * player: PlayerId
        | PlayerZonesMissing of player: PlayerId
        | VisibilityCardMissing of cardId: CardId
        | DeckLookInvalid of player: PlayerId * requested: int * available: int
        | VisibilityScopeInvalid of cardId: CardId
        | ChainLinkMissing of cardId: CardId
        | VisibilityUpdateFailed of cardId: CardId

    let create firstPlayer turnNumber phase zones lifePoints : BoardState =
        {
            PlayerTurn = firstPlayer
            TurnNumber = turnNumber
            Phase = phase
            Zones = zones
            LifePoints = lifePoints
            GameOver = None
            Chain = []
            AdditionalVisibility = []
        }

    let private opponentOf =
        function
        | Player1 -> Player2
        | Player2 -> Player1

    let private updateZones (state: BoardState) (player: PlayerId) (zones: PlayerZones) =
        { state with Zones = state.Zones |> Map.add player zones }

    let private removeVisibilityForCard (state: BoardState) (cardId: CardId) =
        { state with
            AdditionalVisibility =
                state.AdditionalVisibility
                |> List.filter (fun entry -> entry.card.id <> cardId) }

    let private findFieldMonster (state: BoardState) (cardId: CardId) =
        state.Zones
        |> Map.toList
        |> List.tryPick (fun (player, zones) ->
            zones.MonsterZones
            |> List.mapi (fun index monster ->
                monster
                |> Option.bind (fun fieldMonster ->
                    if fieldMonster.Card.id = cardId then
                        Some (player, zones, index, fieldMonster)
                    else
                        None))
            |> List.tryPick id)

    let private findFieldCardLocation (state: BoardState) (cardId: CardId) =
        state.Zones
        |> Map.toList
        |> List.tryPick (fun (player, zones) ->
            let monster =
                zones.MonsterZones
                |> List.mapi (fun index monster ->
                    monster
                    |> Option.bind (fun fieldMonster ->
                        if fieldMonster.Card.id = cardId then
                            Some (FieldZone.MonsterZone index)
                        else
                            None))
                |> List.tryPick id

            match monster with
            | Some zone -> Some (player, zones, zone)
            | None ->
                let spellTrap =
                    zones.SpellTrapZones
                    |> List.mapi (fun index spellTrap ->
                        spellTrap
                        |> Option.bind (fun fieldSpellTrap ->
                            if fieldSpellTrap.Card.id = cardId then
                                Some (FieldZone.SpellTrapZone index)
                            else
                                None))
                    |> List.tryPick id

                match spellTrap with
                | Some zone -> Some (player, zones, zone)
                | None ->
                    match zones.FieldZone with
                    | Some fieldSpell when fieldSpell.Card.id = cardId ->
                        Some (player, zones, FieldSpellZone)
                    | _ -> None)

    let private findFieldCardData (state: BoardState) (cardId: CardId) =
        findFieldCardLocation state cardId
        |> Option.bind (fun (player, zones, zone) ->
            match zone with
            | FieldZone.MonsterZone index ->
                zones.MonsterZones.[index] |> Option.map (fun monster -> monster.Card)
            | FieldZone.SpellTrapZone index ->
                zones.SpellTrapZones.[index] |> Option.map (fun spellTrap -> spellTrap.Card)
            | FieldSpellZone ->
                zones.FieldZone |> Option.map (fun fieldSpell -> fieldSpell.Card)
            |> Option.map (fun card -> player, zones, zone, card))

    let private updateMonsterInZone
        (state: BoardState)
        (player: PlayerId)
        (zones: PlayerZones)
        (zoneIndex: int)
        (monster: FieldMonster)
        =
        let updatedMonsterZones =
            zones.MonsterZones
            |> List.mapi (fun i existing -> if i = zoneIndex then Some monster else existing)

        updateZones state player { zones with MonsterZones = updatedMonsterZones }

    let private updateMonsterModifier
        (state: BoardState)
        (cardId: CardId)
        (update: FieldMonster -> FieldMonster)
        : Result<BoardState, BoardError> =
        match findFieldMonster state cardId with
        | None -> Error (CardNotOnField cardId)
        | Some (player, zones, zoneIndex, monster) ->
            Ok (updateMonsterInZone state player zones zoneIndex (update monster))

    let private moveFieldCardToGraveyard (state: BoardState) (cardId: CardId) : Result<BoardState, BoardError> =
        match findFieldCardLocation state cardId with
        | None -> Error (CardNotOnField cardId)
        | Some (player, zones, FieldZone.MonsterZone zoneIndex) ->
            match zones.MonsterZones.[zoneIndex] with
            | None -> Error (CardNotOnField cardId)
            | Some monster ->
                let updatedMonsterZones =
                    zones.MonsterZones
                    |> List.mapi (fun index existing -> if index = zoneIndex then None else existing)

                Ok (
                    updateZones
                        state
                        player
                        {
                            zones with
                                MonsterZones = updatedMonsterZones
                                Graveyard = monster.Card :: zones.Graveyard
                        }
                )
        | Some (player, zones, FieldZone.SpellTrapZone zoneIndex) ->
            match zones.SpellTrapZones.[zoneIndex] with
            | None -> Error (CardNotOnField cardId)
            | Some spellTrap ->
                let updatedSpellTrapZones =
                    zones.SpellTrapZones
                    |> List.mapi (fun index existing -> if index = zoneIndex then None else existing)

                Ok (
                    updateZones
                        state
                        player
                        {
                            zones with
                                SpellTrapZones = updatedSpellTrapZones
                                Graveyard = spellTrap.Card :: zones.Graveyard
                        }
                )
        | Some (player, zones, FieldSpellZone) ->
            match zones.FieldZone with
            | None -> Error (CardNotOnField cardId)
            | Some fieldSpell ->
                Ok (
                    updateZones
                        state
                        player
                        {
                            zones with
                                FieldZone = None
                                Graveyard = fieldSpell.Card :: zones.Graveyard
                        }
                )

    let private applyDrawn (state: BoardState) (player: PlayerId) (count: int) =
        let rec drawN remaining current =
            if remaining <= 0 || current.GameOver.IsSome then
                current
            else
                let zones = current.Zones.[player]

                match zones.Deck with
                | [] ->
                    { current with GameOver = Some (opponentOf player, DeckOut player) }
                | card :: restDeck ->
                    let updatedZones = {
                        zones with
                            Deck = restDeck
                            Hand = card :: zones.Hand
                    }

                    drawN (remaining - 1) (updateZones current player updatedZones)

        drawN count state

    let private removeCardFromHand (zones: PlayerZones) (cardId: CardId) =
        { zones with Hand = zones.Hand |> List.filter (fun card -> card.id <> cardId) }

    let private fieldSpellTrapFromPosition (card: CardData) (position: SpellTrapPosition) (turnNumber: int) = {
        Card = card
        Position = position
        SetOnTurn = if position = FaceDown then Some turnNumber else None
        EquippedTo = None
        ActivatedOnTurn = if position = FaceUp then Some turnNumber else None
    }

    let private fieldSpellTrapFaceUp
        (card: CardData)
        (setOnTurn: int option)
        (equippedTo: CardId option)
        (activatedOnTurn: int option)
        =
        {
            Card = card
            Position = FaceUp
            SetOnTurn = setOnTurn
            EquippedTo = equippedTo
            ActivatedOnTurn = activatedOnTurn
        }

    let private modificationSource =
        function
        | AttackIncrease (_, source)
        | AttackDecrease (_, source)
        | DefenseIncrease (_, source)
        | DefenseDecrease (_, source)
        | SwapAttackAndDefense source
        | OriginalAttackDefense (_, _, source) -> source

    let private removeResolvedLink (chain: CardId list) (cardId: CardId) =
        match List.rev chain with
        | id :: rest when id = cardId -> Some (List.rev rest)
        | rev ->
            match List.tryFindIndex (fun id -> id = cardId) rev with
            | None -> None
            | Some index ->
                rev
                |> List.indexed
                |> List.choose (fun (i, id) -> if i = index then None else Some id)
                |> List.rev
                |> Some

    let private tryCardInPlayerHand (state: BoardState) (player: PlayerId) (cardId: CardId) =
        match Map.tryFind player state.Zones with
        | None -> None
        | Some zones ->
            zones.Hand
            |> List.tryFind (fun card -> card.id = cardId)
            |> Option.map (fun card -> zones, card)

    let private placeMonsterFromHand
        (state: BoardState)
        (player: PlayerId)
        (cardId: CardId)
        (zoneIndex: int)
        (position: Position)
        (consumeNormalSummon: bool)
        : Result<BoardState, BoardError> =
        match tryCardInPlayerHand state player cardId with
        | None ->
            match Map.tryFind player state.Zones with
            | None -> Error (PlayerZonesMissing player)
            | Some _ -> Error (CardNotInHand (cardId, player))
        | Some (zones, card) ->
            match List.tryItem zoneIndex zones.MonsterZones with
            | None -> Error (InvalidZoneKind (FieldZone.MonsterZone zoneIndex))
            | Some (Some _) -> Error (ZoneOccupied (FieldZone.MonsterZone zoneIndex, player))
            | Some None ->
                let fieldMonster = {
                    Card = card
                    Position = position
                    SummonedOnTurn = state.TurnNumber
                    PositionChangedOnTurn = None
                    AttackedOnTurn = None
                    Modifications = []
                }

                let updatedMonsterZones =
                    zones.MonsterZones
                    |> List.mapi (fun index existing -> if index = zoneIndex then Some fieldMonster else existing)

                let updatedZones = {
                    removeCardFromHand zones cardId with
                        MonsterZones = updatedMonsterZones
                        NormalSummonOnTurn =
                            if consumeNormalSummon then
                                Some state.TurnNumber
                            else
                                zones.NormalSummonOnTurn
                }

                Ok (updateZones state player updatedZones)

    let private placeSpellTrapFromHand
        (state: BoardState)
        (player: PlayerId)
        (cardId: CardId)
        (zoneIndex: int)
        (position: SpellTrapPosition)
        : Result<BoardState, BoardError> =
        match tryCardInPlayerHand state player cardId with
        | None ->
            match Map.tryFind player state.Zones with
            | None -> Error (PlayerZonesMissing player)
            | Some _ -> Error (CardNotInHand (cardId, player))
        | Some (zones, card) ->
            match List.tryItem zoneIndex zones.SpellTrapZones with
            | None -> Error (InvalidZoneKind (FieldZone.SpellTrapZone zoneIndex))
            | Some (Some _) -> Error (ZoneOccupied (FieldZone.SpellTrapZone zoneIndex, player))
            | Some None ->
                let fieldSpellTrap = fieldSpellTrapFromPosition card position state.TurnNumber

                let updatedSpellTrapZones =
                    zones.SpellTrapZones
                    |> List.mapi (fun index existing ->
                        if index = zoneIndex then
                            Some fieldSpellTrap
                        else
                            existing)

                Ok (
                    updateZones
                        state
                        player
                        {
                            removeCardFromHand zones cardId with
                                SpellTrapZones = updatedSpellTrapZones
                        }
                )

    let private placeFieldSpellFromHand
        (state: BoardState)
        (player: PlayerId)
        (cardId: CardId)
        (position: SpellTrapPosition)
        : Result<BoardState, BoardError> =
        match tryCardInPlayerHand state player cardId with
        | None ->
            match Map.tryFind player state.Zones with
            | None -> Error (PlayerZonesMissing player)
            | Some _ -> Error (CardNotInHand (cardId, player))
        | Some (zones, card) ->
            match zones.FieldZone with
            | Some _ -> Error (ZoneOccupied (FieldSpellZone, player))
            | None ->
                let fieldSpellTrap = fieldSpellTrapFromPosition card position state.TurnNumber

                Ok (
                    updateZones
                        state
                        player
                        {
                            removeCardFromHand zones cardId with
                                FieldZone = Some fieldSpellTrap
                        }
                )

    let private appendChain (state: BoardState) (cardId: CardId) =
        { state with Chain = state.Chain @ [ cardId ] }

    let private activateSpellTrapAt
        (state: BoardState)
        (player: PlayerId)
        (cardId: CardId)
        (zoneIndex: int)
        : Result<BoardState, BoardError> =
        match tryCardInPlayerHand state player cardId with
        | Some _ ->
            placeSpellTrapFromHand state player cardId zoneIndex FaceUp
            |> Result.map (fun afterPlace -> appendChain afterPlace cardId)
        | None ->
            match Map.tryFind player state.Zones with
            | None -> Error (PlayerZonesMissing player)
            | Some zones ->
                match List.tryItem zoneIndex zones.SpellTrapZones |> Option.flatten with
                | Some spellTrap when spellTrap.Card.id = cardId ->
                    let updatedSpellTrap =
                        fieldSpellTrapFaceUp
                            spellTrap.Card
                            spellTrap.SetOnTurn
                            spellTrap.EquippedTo
                            (Some state.TurnNumber)

                    let updatedSpellTrapZones =
                        zones.SpellTrapZones
                        |> List.mapi (fun index existing ->
                            if index = zoneIndex then
                                Some updatedSpellTrap
                            else
                                existing)

                    Ok (
                        updateZones state player { zones with SpellTrapZones = updatedSpellTrapZones }
                        |> fun afterFaceUp -> appendChain afterFaceUp cardId
                    )
                | _ -> Error (CardNotOnField cardId)

    let private activateFieldSpellAt (state: BoardState) (player: PlayerId) (cardId: CardId) : Result<BoardState, BoardError> =
        match tryCardInPlayerHand state player cardId with
        | Some _ ->
            placeFieldSpellFromHand state player cardId FaceUp
            |> Result.map (fun afterPlace -> appendChain afterPlace cardId)
        | None ->
            match Map.tryFind player state.Zones with
            | None -> Error (PlayerZonesMissing player)
            | Some zones ->
                match zones.FieldZone with
                | Some fieldSpell when fieldSpell.Card.id = cardId ->
                    let updatedFieldSpell =
                        fieldSpellTrapFaceUp
                            fieldSpell.Card
                            fieldSpell.SetOnTurn
                            fieldSpell.EquippedTo
                            (Some state.TurnNumber)

                    Ok (
                        updateZones state player { zones with FieldZone = Some updatedFieldSpell }
                        |> fun afterFaceUp -> appendChain afterFaceUp cardId
                    )
                | _ -> Error (CardNotOnField cardId)

    let private applyPhase (state: BoardState) (phase: Phase) =
        { state with Phase = phase }

    let private applyDamageTiming (state: BoardState) (context: AttackContext) (timing: DamageTiming) =
        { state with Phase = BattlePhase (Damage (context, timing)) }

    let private applyTurnEnded (state: BoardState) =
        { state with
            PlayerTurn = opponentOf state.PlayerTurn
            TurnNumber = state.TurnNumber + 1 }

    let private applyOne (state: BoardState) (event: Event) : Result<BoardState, BoardError> =
        match event with
        | Summoned (cardId, zone, player) ->
            match zone with
            | FieldZone.MonsterZone zoneIndex ->
                placeMonsterFromHand state player cardId zoneIndex FaceUpAttack true
            | FieldZone.SpellTrapZone _
            | FieldSpellZone -> Error (InvalidZoneKind zone)

        | SpecialSummoned (cardId, zone, player, position) ->
            match zone with
            | FieldZone.MonsterZone zoneIndex ->
                placeMonsterFromHand state player cardId zoneIndex position false
            | FieldZone.SpellTrapZone _
            | FieldSpellZone -> Error (InvalidZoneKind zone)

        | Event.Set (cardId, zone, player) ->
            match zone with
            | FieldZone.MonsterZone zoneIndex ->
                placeMonsterFromHand state player cardId zoneIndex FaceDownDefense true
            | FieldZone.SpellTrapZone zoneIndex ->
                placeSpellTrapFromHand state player cardId zoneIndex FaceDown
            | FieldSpellZone ->
                placeFieldSpellFromHand state player cardId FaceDown

        | FlipSummoned cardId ->
            match findFieldMonster state cardId with
            | None -> Error (CardNotOnField cardId)
            | Some (player, zones, zoneIndex, monster) ->
                let updatedMonster = {
                    monster with
                        Position = FaceUpAttack
                        PositionChangedOnTurn = Some state.TurnNumber
                }

                Ok (updateMonsterInZone state player zones zoneIndex updatedMonster)

        | Flipped cardId ->
            match findFieldMonster state cardId with
            | None -> Error (CardNotOnField cardId)
            | Some (player, zones, zoneIndex, monster) ->
                let updatedMonster = { monster with Position = FaceUpDefense }
                Ok (updateMonsterInZone state player zones zoneIndex updatedMonster)

        | ChangedPosition cardId ->
            match findFieldMonster state cardId with
            | None -> Error (CardNotOnField cardId)
            | Some (player, zones, zoneIndex, monster) ->
                let newPosition =
                    match monster.Position with
                    | FaceUpAttack -> FaceUpDefense
                    | FaceUpDefense -> FaceUpAttack
                    | FaceDownDefense -> monster.Position

                let updatedMonster = {
                    monster with
                        Position = newPosition
                        PositionChangedOnTurn = Some state.TurnNumber
                }

                Ok (updateMonsterInZone state player zones zoneIndex updatedMonster)

        | DeclaredAttack (attackerCardId, _) ->
            match findFieldMonster state attackerCardId with
            | None -> Error (CardNotOnField attackerCardId)
            | Some (player, zones, zoneIndex, monster) ->
                let updated = { monster with AttackedOnTurn = Some state.TurnNumber }
                Ok (updateMonsterInZone state player zones zoneIndex updated)

        | Tributed cardId ->
            moveFieldCardToGraveyard state cardId

        | LifePointsLost (player, amount) ->
            let current = state.LifePoints.[player]
            Ok { state with LifePoints = state.LifePoints |> Map.add player (current - amount) }

        | LookedAtDeck (player, cardIds, _sourceCardId) ->
            match Map.tryFind player state.Zones with
            | None -> Error (PlayerZonesMissing player)
            | Some zones ->
                let count = List.length cardIds
                let available = List.length zones.Deck

                if count = 0 || available < count then
                    Error (DeckLookInvalid (player, count, available))
                else
                    let lookedCards, restDeck = List.splitAt count zones.Deck

                    let newEntries =
                        lookedCards
                        |> List.map (fun card -> { card = card; scope = Private player })

                    Ok
                        { updateZones state player { zones with Deck = restDeck } with
                            AdditionalVisibility = state.AdditionalVisibility @ newEntries }

        | PlacedOnDeckTop cardId ->
            match state.AdditionalVisibility |> List.tryFind (fun entry -> entry.card.id = cardId) with
            | None -> Error (VisibilityCardMissing cardId)
            | Some entry ->
                match entry.scope with
                | Public -> Error (VisibilityScopeInvalid cardId)
                | Private owner ->
                    match Map.tryFind owner state.Zones with
                    | None -> Error (PlayerZonesMissing owner)
                    | Some zones ->
                        Ok
                            { updateZones state owner { zones with Deck = entry.card :: zones.Deck } with
                                AdditionalVisibility =
                                    state.AdditionalVisibility
                                    |> List.filter (fun e -> e.card.id <> cardId) }

        | Destroyed cardId ->
            moveFieldCardToGraveyard state cardId
            |> Result.map (fun afterGy -> removeVisibilityForCard afterGy cardId)

        | Drawn (player, count) ->
            Ok (applyDrawn state player count)

        | Revealed cardId ->
            match findFieldCardData state cardId with
            | None -> Error (VisibilityUpdateFailed cardId)
            | Some (_, _, _, card) ->
                Ok
                    { state with
                        AdditionalVisibility =
                            state.AdditionalVisibility @ [ { card = card; scope = Public } ] }

        | Unrevealed cardId ->
            if state.AdditionalVisibility |> List.exists (fun entry -> entry.card.id = cardId) then
                Ok (removeVisibilityForCard state cardId)
            else
                Error (VisibilityUpdateFailed cardId)

        | ReturnedToHand cardId ->
            match findFieldMonster state cardId with
            | None -> Error (CardNotOnField cardId)
            | Some (player, zones, zoneIndex, monster) ->
                let updatedMonsterZones =
                    zones.MonsterZones
                    |> List.mapi (fun index existing -> if index = zoneIndex then None else existing)

                Ok (
                    updateZones
                        state
                        player
                        {
                            zones with
                                MonsterZones = updatedMonsterZones
                                Hand = zones.Hand @ [ monster.Card ]
                        }
                )

        | LifePointsGained (player, amount) ->
            let current = state.LifePoints.[player]
            Ok { state with LifePoints = state.LifePoints |> Map.add player (current + amount) }

        | ModificationApplied (monsterCardId, modification) ->
            updateMonsterModifier state monsterCardId (fun monster ->
                { monster with Modifications = monster.Modifications @ [ modification ] })

        | ModificationRemoved (monsterCardId, sourceCard) ->
            updateMonsterModifier state monsterCardId (fun monster ->
                { monster with
                    Modifications =
                        monster.Modifications
                        |> List.filter (fun modification -> modificationSource modification <> sourceCard) })

        | TurnEnded -> Ok (applyTurnEnded state)

        | Equipped (equipCardId, monsterCardId) ->
            state.Zones
            |> Map.toList
            |> List.tryPick (fun (player, zones) ->
                zones.SpellTrapZones
                |> List.mapi (fun index spellTrap ->
                    match spellTrap with
                    | Some fieldSpellTrap when fieldSpellTrap.Card.id = equipCardId ->
                        Some (player, zones, index, fieldSpellTrap)
                    | _ -> None)
                |> List.tryPick id)
            |> function
            | None -> Error (CardNotOnField equipCardId)
            | Some (player, zones, zoneIndex, fieldSpellTrap) ->
                let updatedSpellTrap = { fieldSpellTrap with EquippedTo = Some monsterCardId }

                let updatedSpellTrapZones =
                    zones.SpellTrapZones
                    |> List.mapi (fun index existing ->
                        if index = zoneIndex then
                            Some updatedSpellTrap
                        else
                            existing)

                Ok (updateZones state player { zones with SpellTrapZones = updatedSpellTrapZones })

        | Activated (cardId, zone, player) ->
            match zone with
            | FieldZone.SpellTrapZone zoneIndex ->
                activateSpellTrapAt state player cardId zoneIndex
            | FieldSpellZone ->
                activateFieldSpellAt state player cardId
            | FieldZone.MonsterZone _ -> Error (InvalidZoneKind zone)

        | Resolved cardId ->
            // Idempotent remove: Duel currently drops the link before emitting Resolved, so the
            // board projection may already lack cardId until Board.Chain becomes authoritative.
            match removeResolvedLink state.Chain cardId with
            | None -> Ok state
            | Some chain -> Ok { state with Chain = chain }

        | EnterDrawPhase ->
            Ok (applyPhase state DrawPhase)

        | EnterMainPhase1 ->
            Ok (applyPhase state MainPhase1)

        | EnterBattlePhaseStart ->
            Ok (applyPhase state (BattlePhase BattleStep.Start))

        | EnterBattleStep ->
            Ok (applyPhase state (BattlePhase BattleStep.Battle))

        | EnterBattlePhaseEnd ->
            Ok (applyPhase state (BattlePhase BattleStep.End))

        | EnterMainPhase2 ->
            Ok (applyPhase state MainPhase2)

        | EnterEndPhase ->
            Ok (applyPhase state EndPhase)

        | EnterStartOfDamageStep context ->
            Ok (applyDamageTiming state context DamageTiming.Start)

        | EnterBeforeDamageCalculation context ->
            Ok (applyDamageTiming state context DamageTiming.BeforeDamageCalculation)

        | EnterDamageCalculation (context, flipped) ->
            Ok (applyDamageTiming state context (DamageTiming.DamageCalculation flipped))

        | EnterAfterDamageCalculation (context, flipped, destroyed) ->
            Ok (applyDamageTiming state context (DamageTiming.AfterDamageCalculation (flipped, destroyed)))

        | EnterEndOfDamageStep (context, destroyed) ->
            Ok (applyDamageTiming state context (DamageTiming.End destroyed))

        | GameOver (winner, reason) ->
            Ok { state with GameOver = Some (winner, reason) }

    let apply (state: BoardState) (events: Events) : Result<BoardState, BoardError> =
        List.fold
            (fun acc event ->
                match acc with
                | Error e -> Error e
                | Ok current -> applyOne current event)
            (Ok state)
            events
