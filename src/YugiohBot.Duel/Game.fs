namespace YugiohBot.Duel

module internal Game =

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

    let private attackContext attackerId target = {
        attackerId = attackerId
        target = target
    }

    let private withDamagePhase state attackerId target timing =
        { state with
            Phase = BattlePhase (Damage (attackContext attackerId target, timing)) }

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

    let private getPlayerTurnZones (state: GameState) =
        GameQueriesImpl.playerTurnZones state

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

    let private updateMonsterModifier
        (state: GameState)
        (cardId: CardId)
        (update: FieldMonster -> FieldMonster)
        : GameState =
        match GameQueriesImpl.findFieldMonsterByCardId state cardId with
        | None -> state
        | Some (player, zoneIndex, monster) ->
            let zones = state.Zones.[player]
            updateMonsterInZone state player zones zoneIndex (update monster)

    let private findCardOnField (state: GameState) (cardId: CardId) : Card option =
        match GameQueriesImpl.findCardLocation state cardId with
        | OnField (player, FieldZone.MonsterZone zoneIndex) ->
            state.Zones.[player].MonsterZones.[zoneIndex] |> Option.map (fun monster -> monster.Card)
        | OnField (player, FieldZone.SpellTrapZone zoneIndex) ->
            state.Zones.[player].SpellTrapZones.[zoneIndex] |> Option.map (fun spellTrap -> spellTrap.Card)
        | OnField (player, FieldSpellZone) ->
            state.Zones.[player].FieldZone |> Option.map (fun fieldSpell -> fieldSpell.Card)
        | _ -> None

    let private moveFieldCardToGraveyard (state: GameState) (cardId: CardId) : GameState =
        match GameQueriesImpl.findCardLocation state cardId with
        | OnField (player, FieldZone.MonsterZone zoneIndex) ->
            match state.Zones.[player].MonsterZones.[zoneIndex] with
            | None -> state
            | Some monster ->
                let zones = state.Zones.[player]

                let updatedMonsterZones =
                    zones.MonsterZones
                    |> List.mapi (fun index existing -> if index = zoneIndex then None else existing)

                let updatedZones = {
                    zones with
                        MonsterZones = updatedMonsterZones
                        Graveyard = monster.Card :: zones.Graveyard
                }

                { state with Zones = state.Zones |> Map.add player updatedZones }

        | OnField (player, FieldZone.SpellTrapZone zoneIndex) ->
            match state.Zones.[player].SpellTrapZones.[zoneIndex] with
            | None -> state
            | Some spellTrap ->
                let zones = state.Zones.[player]

                let updatedSpellTrapZones =
                    zones.SpellTrapZones
                    |> List.mapi (fun index existing -> if index = zoneIndex then None else existing)

                let updatedZones = {
                    zones with
                        SpellTrapZones = updatedSpellTrapZones
                        Graveyard = spellTrap.Card :: zones.Graveyard
                }

                { state with Zones = state.Zones |> Map.add player updatedZones }

        | OnField (player, FieldSpellZone) ->
            match state.Zones.[player].FieldZone with
            | None -> state
            | Some fieldSpell ->
                let zones = state.Zones.[player]

                let updatedZones = {
                    zones with
                        FieldZone = None
                        Graveyard = fieldSpell.Card :: zones.Graveyard
                }

                { state with Zones = state.Zones |> Map.add player updatedZones }

        | _ -> state

    let private applyLifePointDamage (state: GameState) (player: PlayerId) (amount: int) : GameState =
        let current = state.LifePoints.[player]
        { state with LifePoints = state.LifePoints |> Map.add player (current - amount) }

    let private opponentHasMonsters (state: GameState) =
        let opponent = opponentOf state.PlayerTurn
        state.Zones.[opponent].MonsterZones |> List.exists Option.isSome

    let private checkLifePointGameOver (state: GameState) : GameState =
        state.LifePoints
        |> Map.toList
        |> List.tryFind (fun (_, lifePoints) -> lifePoints <= 0)
        |> function
            | None -> state
            | Some (loser, _) ->
                let winner = opponentOf loser
                { state with GameOver = Some (winner, LifePointsDepleted loser) }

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

    let private collectAllFieldCards (state: GameState) : Card list =
        state.Zones
        |> Map.toList
        |> List.collect (fun (_, zones) ->
            [
                yield! zones.MonsterZones |> List.choose (Option.map (fun fieldMonster -> fieldMonster.Card))
                yield! zones.SpellTrapZones |> List.choose (Option.map (fun spellTrap -> spellTrap.Card))
                match zones.FieldZone with
                | Some fieldSpell -> yield fieldSpell.Card
                | None -> ()
            ])

    let private collectAllGraveyardCards (state: GameState) : Card list =
        state.Zones
        |> Map.toList
        |> List.collect (fun (_, zones) -> zones.Graveyard)

    let private shouldInvokeContinuousEffect (state: GameState) (card: Card) =
        match GameQueriesImpl.findCardLocation state card.id with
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

    let private fieldSpellTrapFaceDown (card: Card) (turnNumber: int) = {
        Card = card
        Position = FaceDown
        SetOnTurn = Some turnNumber
        EquippedTo = None
    }

    let private fieldSpellTrapFaceUp (card: Card) (setOnTurn: int option) (equippedTo: CardId option) = {
        Card = card
        Position = FaceUp
        SetOnTurn = setOnTurn
        EquippedTo = equippedTo
    }

    let private removeCardFromHand (zones: PlayerZones) (cardId: CardId) =
        { zones with Hand = zones.Hand |> List.filter (fun card -> card.id <> cardId) }

    let private placeSpellTrapFromHand
        (state: GameState)
        (player: PlayerId)
        (card: Card)
        (zoneIndex: int)
        (position: SpellTrapPosition)
        (setOnTurn: int option)
        : GameState =
        let zones = state.Zones.[player]

        let fieldSpellTrap = {
            Card = card
            Position = position
            SetOnTurn = setOnTurn
            EquippedTo = None
        }

        let updatedSpellTrapZones =
            zones.SpellTrapZones
            |> List.mapi (fun index existing -> if index = zoneIndex then Some fieldSpellTrap else existing)

        let updatedZones = {
            removeCardFromHand zones card.id with
                SpellTrapZones = updatedSpellTrapZones
        }

        { state with Zones = state.Zones |> Map.add player updatedZones }

    let private placeFieldSpellFromHand
        (state: GameState)
        (player: PlayerId)
        (card: Card)
        (position: SpellTrapPosition)
        (setOnTurn: int option)
        : GameState =
        let zones = state.Zones.[player]

        let fieldSpellTrap = {
            Card = card
            Position = position
            SetOnTurn = setOnTurn
            EquippedTo = None
        }

        let updatedZones = {
            removeCardFromHand zones card.id with
                FieldZone = Some fieldSpellTrap
        }

        { state with Zones = state.Zones |> Map.add player updatedZones }

    let private modificationSource = function
        | AttackIncrease (_, source) | AttackDecrease (_, source)
        | DefenseIncrease (_, source) | DefenseDecrease (_, source)
        | SwapAttackAndDefense source -> source

    let rec private applyEvent (state: GameState) (event: GameEvent) : GameState =
        match event with
        | Summoned (cardId, zoneIndex) ->
            let player = state.ActivePlayer
            let zones = state.Zones.[player]

            match zones.Hand |> List.tryFind (fun card -> card.id = cardId) with
            | None -> state
            | Some card ->
                let fieldMonster = {
                    Card = card
                    Position = FaceUpAttack
                    SummonedOnTurn = state.TurnNumber
                    PositionChangedOnTurn = None
                    AttackedOnTurn = None
                    Modifications = []
                }

                let updatedMonsterZones =
                    zones.MonsterZones
                    |> List.mapi (fun index existing -> if index = zoneIndex then Some fieldMonster else existing)

                let updatedZones = {
                    zones with
                        Hand = zones.Hand |> List.filter (fun c -> c.id <> cardId)
                        MonsterZones = updatedMonsterZones
                        NormalSummonOnTurn = Some state.TurnNumber
                }

                { state with Zones = state.Zones |> Map.add player updatedZones }

        | Set (cardId, zoneIndex) ->
            let player = state.ActivePlayer
            let zones = state.Zones.[player]

            match zones.Hand |> List.tryFind (fun card -> card.id = cardId) with
            | None -> state
            | Some card ->
                let fieldMonster = {
                    Card = card
                    Position = FaceDownDefense
                    SummonedOnTurn = state.TurnNumber
                    PositionChangedOnTurn = None
                    AttackedOnTurn = None
                    Modifications = []
                }

                let updatedMonsterZones =
                    zones.MonsterZones
                    |> List.mapi (fun index existing -> if index = zoneIndex then Some fieldMonster else existing)

                let updatedZones = {
                    zones with
                        Hand = zones.Hand |> List.filter (fun c -> c.id <> cardId)
                        MonsterZones = updatedMonsterZones
                        NormalSummonOnTurn = Some state.TurnNumber
                }

                { state with Zones = state.Zones |> Map.add player updatedZones }

        | FlipSummoned cardId ->
            match GameQueriesImpl.findFieldMonsterByCardId state cardId with
            | None -> state
            | Some (player, zoneIndex, monster) ->
                let zones = state.Zones.[player]

                let updatedMonster = {
                    monster with
                        Position = FaceUpAttack
                        PositionChangedOnTurn = Some state.TurnNumber
                }

                updateMonsterInZone state player zones zoneIndex updatedMonster

        | Flipped cardId ->
            match GameQueriesImpl.findFieldMonsterByCardId state cardId with
            | None -> state
            | Some (player, zoneIndex, monster) ->
                let zones = state.Zones.[player]

                let updatedMonster = { monster with Position = FaceUpDefense }

                updateMonsterInZone state player zones zoneIndex updatedMonster

        | ChangedPosition cardId ->
            match GameQueriesImpl.findFieldMonsterByCardId state cardId with
            | None -> state
            | Some (player, zoneIndex, monster) ->
                let zones = state.Zones.[player]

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

                updateMonsterInZone state player zones zoneIndex updatedMonster

        | DeclaredAttack (attackerCardId, _) ->
            match GameQueriesImpl.findFieldMonsterByCardId state attackerCardId with
            | None -> state
            | Some (player, zoneIndex, monster) ->
                let zones = state.Zones.[player]
                let updated = { monster with AttackedOnTurn = Some state.TurnNumber }
                updateMonsterInZone state player zones zoneIndex updated

        | Tributed cardId ->
            let cardBeforeMove = findCardOnField state cardId
            let stateAfterGraveyard = moveFieldCardToGraveyard state cardId

            match cardBeforeMove with
            | None -> stateAfterGraveyard
            | Some card ->
                match card.onTributed stateAfterGraveyard with
                | ActionResolution.Resolved events ->
                    events |> List.fold applyEventWithContinuousEffects stateAfterGraveyard
                | ActionResolution.AwaitingInput _ -> stateAfterGraveyard

        | LifePointsLost (player, amount) ->
            applyLifePointDamage state player amount

        | LookedAtDeck (player, cardIds) ->
            let zones = state.Zones.[player]
            let count = List.length cardIds

            if count = 0 || List.length zones.Deck < count then
                state
            else
                let lookedCards, restDeck = List.splitAt count zones.Deck

                { state with
                    Zones = state.Zones |> Map.add player { zones with Deck = restDeck }
                    AdditionalVisibility =
                        Some {
                            lookedCards = lookedCards
                            visibleTo = player
                        } }

        | PlacedOnDeckTop cardId ->
            let player = state.ActivePlayer
            let zones = state.Zones.[player]

            match state.AdditionalVisibility with
            | None -> state
            | Some visibility ->
                match visibility.lookedCards |> List.tryFind (fun card -> card.id = cardId) with
                | None -> state
                | Some card ->
                    let remainingLooked =
                        visibility.lookedCards |> List.filter (fun c -> c.id <> cardId)

                    let updatedVisibility =
                        if List.isEmpty remainingLooked then
                            None
                        else
                            Some { visibility with lookedCards = remainingLooked }

                    { state with
                        Zones =
                            state.Zones
                            |> Map.add player { zones with Deck = card :: zones.Deck }
                        AdditionalVisibility = updatedVisibility }

        | Destroyed cardId ->
            let cardBeforeMove = findCardOnField state cardId
            let stateAfterGraveyard = moveFieldCardToGraveyard state cardId

            match cardBeforeMove with
            | None -> stateAfterGraveyard
            | Some card ->
                match card.onDestroyed stateAfterGraveyard with
                | ActionResolution.Resolved events ->
                    events |> List.fold applyEventWithContinuousEffects stateAfterGraveyard
                | ActionResolution.AwaitingInput _ -> stateAfterGraveyard

        | ReturnedToHand cardId ->
            match GameQueriesImpl.findCardLocation state cardId with
            | OnField (player, FieldZone.MonsterZone zoneIndex) ->
                match state.Zones.[player].MonsterZones.[zoneIndex] with
                | None -> state
                | Some monster ->
                    let zones = state.Zones.[player]

                    let updatedMonsterZones =
                        zones.MonsterZones
                        |> List.mapi (fun index existing -> if index = zoneIndex then None else existing)

                    let updatedZones = {
                        zones with
                            MonsterZones = updatedMonsterZones
                            Hand = zones.Hand @ [ monster.Card ]
                    }

                    { state with Zones = state.Zones |> Map.add player updatedZones }
            | _ -> state

        | LifePointsGained (player, amount) ->
            let current = state.LifePoints.[player]
            { state with LifePoints = state.LifePoints |> Map.add player (current + amount) }

        | ModificationApplied (monsterCardId, modification) ->
            updateMonsterModifier state monsterCardId (fun monster ->
                { monster with Modifications = monster.Modifications @ [ modification ] })

        | ModificationRemoved (monsterCardId, sourceCard) ->
            updateMonsterModifier state monsterCardId (fun monster ->
                { monster with
                    Modifications =
                        monster.Modifications
                        |> List.filter (fun modification -> modificationSource modification <> sourceCard) })

        | TurnEnded -> state

        | Equipped (equipCardId, monsterCardId) ->
            state.Zones
            |> Map.toList
            |> List.tryPick (fun (player, zones) ->
                zones.SpellTrapZones
                |> List.mapi (fun index spellTrap ->
                    match spellTrap with
                    | Some fieldSpellTrap when fieldSpellTrap.Card.id = equipCardId ->
                        Some (player, index, fieldSpellTrap)
                    | _ -> None)
                |> List.tryPick id)
            |> function
            | None -> state
            | Some (player, zoneIndex, fieldSpellTrap) ->
                let zones = state.Zones.[player]

                let updatedSpellTrap = { fieldSpellTrap with EquippedTo = Some monsterCardId }

                let updatedSpellTrapZones =
                    zones.SpellTrapZones
                    |> List.mapi (fun index existing -> if index = zoneIndex then Some updatedSpellTrap else existing)

                { state with
                    Zones =
                        state.Zones
                        |> Map.add player { zones with SpellTrapZones = updatedSpellTrapZones } }

        | SpellTrapSet (cardId, zoneIndex) ->
            let player = state.ActivePlayer
            let zones = state.Zones.[player]

            match zones.Hand |> List.tryFind (fun card -> card.id = cardId) with
            | None -> state
            | Some card ->
                let fieldSpellTrap = fieldSpellTrapFaceDown card state.TurnNumber

                let updatedSpellTrapZones =
                    zones.SpellTrapZones
                    |> List.mapi (fun index existing -> if index = zoneIndex then Some fieldSpellTrap else existing)

                let updatedZones = {
                    removeCardFromHand zones cardId with
                        SpellTrapZones = updatedSpellTrapZones
                }

                { state with Zones = state.Zones |> Map.add player updatedZones }

        | FieldSpellSet cardId ->
            let player = state.ActivePlayer
            let zones = state.Zones.[player]

            match zones.Hand |> List.tryFind (fun card -> card.id = cardId) with
            | None -> state
            | Some card ->
                let fieldSpellTrap = fieldSpellTrapFaceDown card state.TurnNumber

                let updatedZones = {
                    removeCardFromHand zones cardId with
                        FieldZone = Some fieldSpellTrap
                }

                { state with Zones = state.Zones |> Map.add player updatedZones }

        | Activated cardId ->
            match GameQueriesImpl.findCardLocation state cardId with
            | OnField (player, FieldZone.SpellTrapZone zoneIndex) ->
                match state.Zones.[player].SpellTrapZones.[zoneIndex] with
                | None -> state
                | Some spellTrap ->
                    let zones = state.Zones.[player]

                    let updatedSpellTrap = fieldSpellTrapFaceUp spellTrap.Card None spellTrap.EquippedTo

                    let updatedSpellTrapZones =
                        zones.SpellTrapZones
                        |> List.mapi (fun index existing -> if index = zoneIndex then Some updatedSpellTrap else existing)

                    { state with
                        Zones =
                            state.Zones
                            |> Map.add player { zones with SpellTrapZones = updatedSpellTrapZones } }
            | OnField (player, FieldSpellZone) ->
                match state.Zones.[player].FieldZone with
                | None -> state
                | Some fieldSpell ->
                    let zones = state.Zones.[player]
                    let updatedFieldSpell = fieldSpellTrapFaceUp fieldSpell.Card None fieldSpell.EquippedTo

                    { state with
                        Zones =
                            state.Zones
                            |> Map.add player { zones with FieldZone = Some updatedFieldSpell } }
            | _ -> state

    and private runContinuousEffectsForEvent (state: GameState) (triggerEvent: GameEvent) : GameState =
        let allCards = collectAllFieldCards state @ collectAllGraveyardCards state

        allCards
        |> List.fold (fun currentState card ->
            if not (shouldInvokeContinuousEffect currentState card) then
                currentState
            else
                match card.continuousEffect currentState triggerEvent with
                | ActionResolution.Resolved [] -> currentState
                | ActionResolution.Resolved events ->
                    List.fold (fun eventState event -> applyEventWithContinuousEffects eventState event) currentState events
                | ActionResolution.AwaitingInput _ -> currentState) state

    and private applyEventWithContinuousEffects (state: GameState) (event: GameEvent) : GameState =
        let stateAfterEvent = applyEvent state event
        runContinuousEffectsForEvent stateAfterEvent event

    let private foldEvents (state: GameState) (events: Events) : GameState =
        events
        |> List.fold applyEventWithContinuousEffects state
        |> checkLifePointGameOver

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

    let private buildSelectSpellTrapZoneContinueWith
        (cardId: CardId)
        (zoneIndices: int list)
        : GameAction -> Result<ActionResolution, GameError> =
        fun action ->
            match action with
            | SelectTarget (Target.SpellTrapZone zoneIndex) when List.contains zoneIndex zoneIndices ->
                Ok (ActionResolution.Resolved [ SpellTrapSet (cardId, zoneIndex) ])
            | SelectTarget (Target.SpellTrapZone zoneIndex) -> Error (InvalidSelectTarget (Target.SpellTrapZone zoneIndex))
            | other -> Error (ActionNotAvailable other)

    let private resolveSetNormalSpellTrap (cardId: CardId) (emptyZoneIndices: int list) : Result<ActionResolution, GameError> =
        match emptyZoneIndices with
        | [] -> Error NoEmptySpellTrapZone
        | [ zoneIndex ] -> Ok (ActionResolution.Resolved [ SpellTrapSet (cardId, zoneIndex) ])
        | zoneIndices ->
            let zoneChoices = zoneIndices |> List.map (fun i -> SelectTarget (Target.SpellTrapZone i))

            Ok (
                ActionResolution.AwaitingInput (
                    [],
                    zoneChoices,
                    buildSelectSpellTrapZoneContinueWith cardId zoneIndices
                )
            )

    let private prepareActivateFromHand (state: GameState) (card: Card) : Result<GameState, GameError> =
        match spellTypeOf card with
        | None -> Error (NotASpell card.id)
        | Some Normal | Some Equip ->
            let zones = getPlayerTurnZones state
            let emptyZones = emptySpellTrapZoneIndices zones

            match emptyZones with
            | [] -> Error NoEmptySpellTrapZone
            | zoneIndex :: _ ->
                Ok (placeSpellTrapFromHand state state.PlayerTurn card zoneIndex FaceUp None)
        | Some Field ->
            let afterOwnDestroy = destroyOwnFieldZoneOccupant state
            let afterOpponentDestroy = destroyOpponentFaceUpFieldSpell afterOwnDestroy

            Ok (placeFieldSpellFromHand afterOpponentDestroy state.PlayerTurn card FaceUp None)

    let private prepareActivateFromField
        (state: GameState)
        (card: Card)
        (player: PlayerId)
        (zone: FieldZone)
        : Result<GameState, GameError> =
        if player <> state.PlayerTurn then
            Error (CardNotOnField card.id)
        else
            match zone with
            | FieldZone.SpellTrapZone zoneIndex ->
                match state.Zones.[player].SpellTrapZones.[zoneIndex] with
                | None -> Error (CardNotOnField card.id)
                | Some { Position = FaceUp } -> Error (CardAlreadyFaceUp card.id)
                | Some { Position = FaceDown } -> Ok state
            | FieldSpellZone ->
                match state.Zones.[player].FieldZone with
                | None -> Error (CardNotOnField card.id)
                | Some { Position = FaceUp } -> Error (CardAlreadyFaceUp card.id)
                | Some { Position = FaceDown } ->
                    Ok (destroyOpponentFaceUpFieldSpell state)
            | FieldZone.MonsterZone _ -> Error (CardNotOnField card.id)

    let private aggregateMainPhaseActions (state: GameState) : GameAction list =
        let zones = getPlayerTurnZones state

        let fromHand =
            zones.Hand
            |> List.collect (fun card ->
                [
                    if card.canNormalSummon state then NormalSummon card.id
                    if card.canNormalSet state || card.canSetSpellTrap state then GameAction.Set card.id
                    if card.canActivate state then Activate card.id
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
                    if card.canFlipSummon state then FlipSummon card.id
                    if card.canChangePosition state then ChangePosition card.id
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

    let private findDefender (state: GameState) (defenderCardId: CardId) : Result<FieldMonster, GameError> =
        let playerTurn = state.PlayerTurn
        let defenderPlayer = opponentOf playerTurn

        match GameQueriesImpl.findCardLocation state defenderCardId with
        | OnField (player, FieldZone.MonsterZone _) when player = playerTurn ->
            Error (CannotAttackOwnMonster defenderCardId)
        | OnField (player, FieldZone.MonsterZone zoneIndex) when player = defenderPlayer ->
            match state.Zones.[player].MonsterZones.[zoneIndex] with
            | Some defender -> Ok defender
            | None -> Error (DefenderNotFound defenderCardId)
        | OnField (_, FieldZone.MonsterZone _) -> Error (DefenderNotFound defenderCardId)
        | _ -> Error (DefenderNotFound defenderCardId)

    let private damageCalculationEvents
        (state: GameState)
        (attackerId: CardId)
        (target: AttackTarget)
        : Events =
        let activePlayer = state.PlayerTurn
        let defenderPlayer = opponentOf activePlayer

        match GameQueriesImpl.findFieldMonsterByCardId state attackerId with
        | None -> []
        | Some (_, _, attacker) ->
            let atkA, _ = GameQueriesImpl.monsterStats attacker

            match target with
            | Direct ->
                [ LifePointsLost (defenderPlayer, atkA) ]
            | AttackTarget.Monster defenderCardId ->
                match findDefender state defenderCardId with
                | Error _ -> []
                | Ok defender ->
                    match defender.Position with
                    | FaceUpAttack ->
                        let atkD, _ = GameQueriesImpl.monsterStats defender

                        if atkA > atkD then
                            [ LifePointsLost (defenderPlayer, atkA - atkD) ]
                        elif atkA < atkD then
                            [ LifePointsLost (activePlayer, atkD - atkA) ]
                        else
                            []
                    | FaceUpDefense | FaceDownDefense ->
                        let _, defD = GameQueriesImpl.monsterStats defender

                        if atkA > defD then
                            []
                        else
                            [ LifePointsLost (activePlayer, defD - atkA) ]

    let private endStepDestroyed
        (state: GameState)
        (attackerId: CardId)
        (target: AttackTarget)
        : CardId[] =
        match target with
        | Direct -> [||]
        | AttackTarget.Monster defenderCardId ->
            match findDefender state defenderCardId with
            | Error _ -> [||]
            | Ok defender ->
                let defenderId = defender.Card.id

                match GameQueriesImpl.findFieldMonsterByCardId state attackerId with
                | None -> [||]
                | Some (_, _, attacker) ->
                    let atkA, _ = GameQueriesImpl.monsterStats attacker

                    match defender.Position with
                    | FaceUpAttack ->
                        let atkD, _ = GameQueriesImpl.monsterStats defender

                        if atkA > atkD then
                            [| defenderId |]
                        elif atkA < atkD then
                            [| attackerId |]
                        else
                            [| defenderId; attackerId |]
                    | FaceUpDefense | FaceDownDefense ->
                        let _, defD = GameQueriesImpl.monsterStats defender

                        if atkA > defD then
                            [| defenderId |]
                        else
                            [||]

    let private eventsForDamageTiming
        (state: GameState)
        (attackerId: CardId)
        (target: AttackTarget)
        (timing: DamageTiming)
        : Events =
        match timing with
        | DamageTiming.Start -> [ DeclaredAttack (attackerId, target) ]
        | DamageTiming.BeforeDamageCalculation ->
            match target with
            | Direct -> []
            | AttackTarget.Monster defenderCardId ->
                match findDefender state defenderCardId with
                | Ok defender when defender.Position = FaceDownDefense -> [ Flipped defenderCardId ]
                | _ -> []
        | DamageTiming.DamageCalculation _ ->
            damageCalculationEvents state attackerId target
        | DamageTiming.AfterDamageCalculation _ -> []
        | DamageTiming.End _ -> []

    let private restorePlayerTurnActivePlayer (state: GameState) : GameState =
        if state.ActivePlayer <> state.PlayerTurn then
            { state with ActivePlayer = state.PlayerTurn }
        else
            state

    let rec private runDamageTimingPipeline
        (state: GameState)
        (attackerId: CardId)
        (target: AttackTarget)
        (timing: DamageTiming)
        : GameState =
        match timing with
        | DamageTiming.Start ->
            let stateAt = withDamagePhase state attackerId target DamageTiming.Start
            let events = eventsForDamageTiming stateAt attackerId target DamageTiming.Start
            let stateAfter = if List.isEmpty events then stateAt else foldEvents stateAt events
            runDamageTimingPipeline stateAfter attackerId target DamageTiming.BeforeDamageCalculation

        | DamageTiming.BeforeDamageCalculation ->
            let stateAt = withDamagePhase state attackerId target DamageTiming.BeforeDamageCalculation
            let events = eventsForDamageTiming stateAt attackerId target DamageTiming.BeforeDamageCalculation
            let stateAfter = if List.isEmpty events then stateAt else foldEvents stateAt events

            let flipped =
                events
                |> List.tryPick (function
                    | Flipped id -> Some id
                    | _ -> None)

            runDamageTimingPipeline stateAfter attackerId target (DamageTiming.DamageCalculation flipped)

        | DamageTiming.DamageCalculation flipped ->
            let stateAt = withDamagePhase state attackerId target (DamageTiming.DamageCalculation flipped)
            let events = eventsForDamageTiming stateAt attackerId target (DamageTiming.DamageCalculation flipped)
            let stateAfter = if List.isEmpty events then stateAt else foldEvents stateAt events
            let destroyed = endStepDestroyed stateAfter attackerId target
            runDamageTimingPipeline stateAfter attackerId target (DamageTiming.AfterDamageCalculation (flipped, destroyed))

        | DamageTiming.AfterDamageCalculation (flipped, destroyed) ->
            let stateAt = withDamagePhase state attackerId target (DamageTiming.AfterDamageCalculation (flipped, destroyed))
            runAfterDamageCalculationResolveFlip stateAt attackerId target flipped destroyed

        | DamageTiming.End destroyed ->
            let stateAt = withDamagePhase state attackerId target (DamageTiming.End destroyed)

            let stateAfter =
                destroyed
                |> Array.fold (fun current cardId -> foldEvents current [ Destroyed cardId ]) stateAt
                |> checkLifePointGameOver

            { stateAfter with Phase = BattlePhase BattleStep.Battle }

    and private runAfterDamageCalculationResolveFlip
        (state: GameState)
        (attackerId: CardId)
        (target: AttackTarget)
        (flipped: CardId option)
        (destroyed: CardId[])
        : GameState =
        match flipped with
        | None -> runDamageTimingPipeline state attackerId target (DamageTiming.End destroyed)
        | Some cardId ->
            match GameQueriesImpl.findFieldMonsterByCardId state cardId with
            | None -> runDamageTimingPipeline state attackerId target (DamageTiming.End destroyed)
            | Some (_, _, monster) ->
                match runResolveFlip state monster.Card with
                | Ok next when next.PendingResolution.IsSome ->
                    { next with
                        Phase =
                            BattlePhase (
                                BattleStep.Damage (
                                    { attackerId = attackerId; target = target },
                                    DamageTiming.AfterDamageCalculation (flipped, destroyed)
                                )
                            ) }
                | Ok next ->
                    runDamageTimingPipeline
                        (restorePlayerTurnActivePlayer next)
                        attackerId
                        target
                        (DamageTiming.End destroyed)
                | Error _ -> runDamageTimingPipeline state attackerId target (DamageTiming.End destroyed)

    and private tryResumeBattleDamage (state: GameState) : GameState =
        match state.PendingResolution, state.Phase with
        | None, BattlePhase (BattleStep.Damage (ctx, DamageTiming.AfterDamageCalculation (_, destroyed))) ->
            runDamageTimingPipeline
                (restorePlayerTurnActivePlayer state)
                ctx.attackerId
                ctx.target
                (DamageTiming.End destroyed)
        | _ -> state

    and private handleCardApplyResult
        (state: GameState)
        (result: Result<ActionResolution, GameError>)
        : Result<GameState, GameError> =
        result
        |> Result.map (function
            | ActionResolution.AwaitingInput (events, choices, continueWith) ->
                { foldEvents state events with
                    PendingResolution = Some { choices = choices; continueWith = continueWith } }
            | ActionResolution.Resolved events ->
                { foldEvents state events with PendingResolution = None }
                |> tryResumeBattleDamage)

    and private runResolveFlip (state: GameState) (card: Card) : Result<GameState, GameError> =
        match GameQueriesImpl.findCardLocation state card.id with
        | OnField (owner, FieldZone.MonsterZone _) ->
            let stateAfterSwitch =
                if owner <> state.PlayerTurn then
                    { state with ActivePlayer = owner }
                else
                    state

            card.resolveFlip stateAfterSwitch
            |> handleCardApplyResult stateAfterSwitch
        | _ -> Ok state

    and private runResolveChangeToAttack (state: GameState) (card: Card) : Result<GameState, GameError> =
        match GameQueriesImpl.findCardLocation state card.id with
        | OnField (owner, FieldZone.MonsterZone _) ->
            let stateAfterSwitch =
                if owner <> state.PlayerTurn then
                    { state with ActivePlayer = owner }
                else
                    state

            card.resolveChangeToAttack stateAfterSwitch
            |> handleCardApplyResult stateAfterSwitch
        | _ -> Ok state

    and private runResolveChangeToDefense (state: GameState) (card: Card) : Result<GameState, GameError> =
        match GameQueriesImpl.findCardLocation state card.id with
        | OnField (owner, FieldZone.MonsterZone _) ->
            let stateAfterSwitch =
                if owner <> state.PlayerTurn then
                    { state with ActivePlayer = owner }
                else
                    state

            card.resolveChangeToDefense stateAfterSwitch
            |> handleCardApplyResult stateAfterSwitch
        | _ -> Ok state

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
                    AdditionalVisibility = None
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
            | Some pending -> pending.choices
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

    let apply (state: GameState) (action: GameAction) : Result<GameState, GameError> =
        if state.GameOver.IsSome then
            Error GameIsOver
        elif state.PendingResolution.IsSome then
            let pending = state.PendingResolution.Value

            if not (List.contains action pending.choices) then
                match action with
                | SelectTarget target -> Error (InvalidSelectTarget target)
                | _ -> Error (ActionNotAvailable action)
            else
                pending.continueWith action
                |> handleCardApplyResult state
        else
            match action with
            | NormalSummon handCardId ->
                if not (canPerformMainPhaseAction state) then
                    Error (ActionNotAvailable action)
                else
                    let zones = getPlayerTurnZones state

                    match zones.Hand |> List.tryFind (fun card -> card.id = handCardId) with
                    | None -> Error (CardNotInHand handCardId)
                    | Some handCard ->
                        handCard.normalSummon state
                        |> handleCardApplyResult state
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
                            handCard.normalSet state
                            |> handleCardApplyResult state
                        | CardInfo.Spell _ ->
                            if not (handCard.canSetSpellTrap state) then
                                Error (NotASpell handCardId)
                            else
                                match spellTypeOf handCard with
                                | None -> Error (NotASpell handCardId)
                                | Some Normal | Some Equip ->
                                    let emptyZones = emptySpellTrapZoneIndices zones
                                    resolveSetNormalSpellTrap handCard.id emptyZones
                                    |> handleCardApplyResult state
                                | Some Field ->
                                    let stateAfterDestroy = destroyOwnFieldZoneOccupant state

                                    handleCardApplyResult stateAfterDestroy (
                                        Ok (ActionResolution.Resolved [ FieldSpellSet handCard.id ])
                                    )
            | SelectTarget _ ->
                Error (ActionNotAvailable action)
            | FlipSummon cardId ->
                if not (canPerformMainPhaseAction state) then
                    Error (ActionNotAvailable action)
                else
                    match GameQueriesImpl.findFieldMonsterByCardId state cardId with
                    | None -> Error (CardNotOnField cardId)
                    | Some (player, _, fieldMonster) when player <> state.PlayerTurn ->
                        Error (CardNotOnField cardId)
                    | Some (_, _, fieldMonster) ->
                        fieldMonster.Card.flipSummon state
                        |> handleCardApplyResult state
                        |> Result.bind (fun stateAfterFlip ->
                            runResolveChangeToAttack stateAfterFlip fieldMonster.Card
                            |> Result.bind (fun stateAfterAttack ->
                                if stateAfterAttack.PendingResolution.IsSome then
                                    Ok stateAfterAttack
                                else
                                    runResolveFlip stateAfterAttack fieldMonster.Card))
            | ChangePosition cardId ->
                if not (canPerformMainPhaseAction state) then
                    Error (ActionNotAvailable action)
                else
                    match GameQueriesImpl.findFieldMonsterByCardId state cardId with
                    | None -> Error (CardNotOnField cardId)
                    | Some (player, _, fieldMonster) when player <> state.PlayerTurn ->
                        Error (CardNotOnField cardId)
                    | Some (_, _, fieldMonster) ->
                        let priorPosition = fieldMonster.Position

                        fieldMonster.Card.changePosition state
                        |> handleCardApplyResult state
                        |> Result.bind (fun stateAfterChange ->
                            match priorPosition with
                            | FaceUpDefense ->
                                runResolveChangeToAttack stateAfterChange fieldMonster.Card
                            | FaceUpAttack ->
                                runResolveChangeToDefense stateAfterChange fieldMonster.Card
                            | FaceDownDefense -> Ok stateAfterChange)
            | ChangePhase (BattlePhase BattleStep.Battle) ->
                match state.Phase with
                | MainPhase1 when state.TurnNumber = 1 -> Error BattlePhaseNotAllowedOnTurnOne
                | MainPhase1 -> Ok { state with Phase = BattlePhase BattleStep.Battle }
                | _ -> Error (ActionNotAvailable action)
            | ChangePhase MainPhase2 ->
                match state.Phase with
                | BattlePhase BattleStep.Battle -> Ok { state with Phase = MainPhase2 }
                | BattlePhase (BattleStep.Damage _) | BattlePhase BattleStep.Start | BattlePhase BattleStep.End ->
                    Error (ActionNotAvailable action)
                | _ -> Error (ActionNotAvailable action)
            | ChangePhase EndPhase ->
                match state.Phase with
                | MainPhase1 | MainPhase2 | BattlePhase BattleStep.Battle ->
                    let nextPlayer = opponentOf state.PlayerTurn

                    let nextState =
                        { state with
                            PlayerTurn = nextPlayer
                            ActivePlayer = nextPlayer
                            TurnNumber = state.TurnNumber + 1 }

                    Ok (advanceToMainPhase1 (applyEventWithContinuousEffects nextState TurnEnded))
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
                    match GameQueriesImpl.findCardLocation state cardId with
                    | InHand player when player = state.PlayerTurn ->
                        let zones = state.Zones.[player]

                        match zones.Hand |> List.tryFind (fun card -> card.id = cardId) with
                        | None -> Error (CardNotInHand cardId)
                        | Some handCard ->
                            if not (handCard.canActivate state) then
                                Error (NotASpell cardId)
                            else
                                match prepareActivateFromHand state handCard with
                                | Error error -> Error error
                                | Ok preparedState ->
                                    handCard.activate preparedState
                                    |> handleCardApplyResult preparedState
                    | OnField (player, zone) ->
                        match findCardOnField state cardId with
                        | None -> Error (CardNotOnField cardId)
                        | Some fieldCard ->
                            if not (fieldCard.canActivate state) then
                                Error (NotASpell cardId)
                            else
                                match prepareActivateFromField state fieldCard player zone with
                                | Error error -> Error error
                                | Ok preparedState ->
                                    fieldCard.activate preparedState
                                    |> handleCardApplyResult preparedState
                    | InHand _ -> Error (CardNotOnField cardId)
                    | _ -> Error (CardNotOnField cardId)

    let applyEvents (state: GameState) (events: Events) : GameState =
        foldEvents state events
