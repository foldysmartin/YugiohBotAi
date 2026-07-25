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

    type private AfterIdle =
        | RemainIdle
        | OpenOpportunityWindow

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

    let internal checkLifePointGameOver (state: GameState) : GameState =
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

    let private fieldSpellTrapFromPosition (card: Card) (position: SpellTrapPosition) (turnNumber: int) = {
        Card = card
        Position = position
        SetOnTurn = if position = FaceDown then Some turnNumber else None
        EquippedTo = None
        ActivatedOnTurn = if position = FaceUp then Some turnNumber else None
    }

    let private fieldSpellTrapFaceUp
        (card: Card)
        (setOnTurn: int option)
        (equippedTo: CardId option)
        (activatedOnTurn: int option)
        = {
        Card = card
        Position = FaceUp
        SetOnTurn = setOnTurn
        EquippedTo = equippedTo
        ActivatedOnTurn = activatedOnTurn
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
            ActivatedOnTurn = None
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
            ActivatedOnTurn = None
        }

        let updatedZones = {
            removeCardFromHand zones card.id with
                FieldZone = Some fieldSpellTrap
        }

        { state with Zones = state.Zones |> Map.add player updatedZones }

    let private modificationSource = function
        | AttackIncrease (_, source) | AttackDecrease (_, source)
        | DefenseIncrease (_, source) | DefenseDecrease (_, source)
        | SwapAttackAndDefense source
        | OriginalAttackDefense (_, _, source) -> source

    let isControlEvent = function
        | PhaseChanged _ | GameOver _ -> true
        | _ -> false

    let private applyPhaseChanged (state: GameState) (phase: Phase) : GameState =
        match phase with
        | DrawPhase ->
            let afterDraw = drawOneCard state
            { afterDraw with Phase = DrawPhase }
        | EndPhase ->
            let nextPlayer = opponentOf state.PlayerTurn

            { state with
                Phase = EndPhase
                PlayerTurn = nextPlayer
                ActivePlayer = nextPlayer
                TurnNumber = state.TurnNumber + 1 }
        | _ -> { state with Phase = phase }

    let internal applyEvent (state: GameState) (event: GameEvent) : GameState =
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

        | SpecialSummoned (cardId, zoneIndex, position) ->
            let player = state.ActivePlayer
            let zones = state.Zones.[player]

            match zones.Hand |> List.tryFind (fun card -> card.id = cardId) with
            | None -> state
            | Some card ->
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
                    zones with
                        Hand = zones.Hand |> List.filter (fun c -> c.id <> cardId)
                        MonsterZones = updatedMonsterZones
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
            moveFieldCardToGraveyard state cardId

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
            moveFieldCardToGraveyard state cardId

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

        | SpellTrapSet (cardId, zoneIndex, position) ->
            let player = state.ActivePlayer
            let zones = state.Zones.[player]

            match zones.Hand |> List.tryFind (fun card -> card.id = cardId) with
            | None -> state
            | Some card ->
                let fieldSpellTrap = fieldSpellTrapFromPosition card position state.TurnNumber

                let updatedSpellTrapZones =
                    zones.SpellTrapZones
                    |> List.mapi (fun index existing -> if index = zoneIndex then Some fieldSpellTrap else existing)

                let updatedZones = {
                    removeCardFromHand zones cardId with
                        SpellTrapZones = updatedSpellTrapZones
                }

                { state with Zones = state.Zones |> Map.add player updatedZones }

        | FieldSpellSet (cardId, position) ->
            let player = state.ActivePlayer
            let zones = state.Zones.[player]

            match zones.Hand |> List.tryFind (fun card -> card.id = cardId) with
            | None -> state
            | Some card ->
                let fieldSpellTrap = fieldSpellTrapFromPosition card position state.TurnNumber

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

                    let updatedSpellTrap =
                        fieldSpellTrapFaceUp
                            spellTrap.Card
                            spellTrap.SetOnTurn
                            spellTrap.EquippedTo
                            (Some state.TurnNumber)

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

                    let updatedFieldSpell =
                        fieldSpellTrapFaceUp
                            fieldSpell.Card
                            fieldSpell.SetOnTurn
                            fieldSpell.EquippedTo
                            (Some state.TurnNumber)

                    { state with
                        Zones =
                            state.Zones
                            |> Map.add player { zones with FieldZone = Some updatedFieldSpell } }
            | _ -> state

        | PhaseChanged phase -> applyPhaseChanged state phase

        | GameOver (winner, reason) -> { state with GameOver = Some (winner, reason) }

    module EventResolver =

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

        let private collectContinuousCards (state: GameState) : Card list =
            collectTriggerCards state
            |> List.filter (fun card -> shouldInvokeContinuousEffect state card)

        let private shouldSkipTriggerForCard (state: GameState) (event: GameEvent) (card: Card) =
            match event with
            | Flipped subjectId when isBattleBeforeDamage state && card.id = subjectId -> true
            | _ -> false

        let private withEffectOwnerActivePlayer (state: GameState) (cardId: CardId) : GameState =
            match GameQueriesImpl.findCardLocation state cardId with
            | OnField (owner, FieldZone.MonsterZone _) when owner <> state.PlayerTurn ->
                { state with ActivePlayer = owner }
            | _ -> state

        let private invokeTrigger (card: Card) (state: GameState) (event: GameEvent) : ActionResolution =
            card.triggerEffect state event

        let rec resolveEvent (state: GameState) (event: GameEvent) : GameState =
            if isControlEvent event then
                applyEvent state event
            else
                let stateAfterApply = applyEvent state event

                match runTriggerEffects stateAfterApply event with
                | TriggerPaused pausedState -> pausedState
                | TriggerComplete stateAfterTriggers -> runContinuousEffects stateAfterTriggers

        and private foldResolvedEvents (state: GameState) (events: Events) : GameState =
            List.fold resolveEvent state events

        and private pauseOnAwaitingInput
            (sourceCardId: CardId)
            (state: GameState)
            (choices: GameAction list)
            (continueWith: GameAction -> Result<ActionResolution, GameError>)
            (declareAsChainLink: bool)
            : GameState =
            let stateWithOwner = withEffectOwnerActivePlayer state sourceCardId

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

        and private isActivatedSubject (event: GameEvent) (cardId: CardId) =
            match event with
            | Activated activatedId when activatedId = cardId -> true
            | _ -> false

        and private isFlipSummonedSubject (event: GameEvent) (cardId: CardId) =
            match event with
            | FlipSummoned flipSummonedId when flipSummonedId = cardId -> true
            | _ -> false

        and private processTriggerResolution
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

        and private runTriggerEffectsForCards (state: GameState) (event: GameEvent) (cards: Card list) : TriggerPassResult =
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

        and private finishDeclaredChain (state: GameState) : GameState =
            if List.isEmpty state.Chain then
                state
            else
                match state.PendingResolution with
                | None
                | Some (FastActionWindow _) ->
                    ChainController.afterChainLinkDeclared state
                | Some (CardInput _) -> state

        and private runTriggerEffects (state: GameState) (event: GameEvent) : TriggerPassResult =
            match runTriggerEffectsForCards state event (collectTriggerCards state) with
            | TriggerPaused paused -> TriggerPaused paused
            | TriggerComplete completed ->
                match event with
                | Activated _
                | FlipSummoned _ -> TriggerComplete (finishDeclaredChain completed)
                | _ -> TriggerComplete completed

        and private runContinuousEffects (state: GameState) : GameState =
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
            |> checkLifePointGameOver

        let replayDeferredBattleFlip (state: GameState) (cardId: CardId) : GameState * bool =
            match GameQueriesImpl.findFieldMonsterByCardId state cardId with
            | None -> state, false
            | Some (_, _, monster) ->
                let stateForEffect = withEffectOwnerActivePlayer state cardId
                let resolution = monster.Card.triggerEffect stateForEffect (Flipped cardId)

                match processTriggerResolution cardId (Flipped cardId) stateForEffect resolution with
                    | None -> state, false
                    | Some (TriggerPaused pausedState) -> pausedState, true
                    | Some (TriggerComplete stateAfterEvents) -> stateAfterEvents, false

    let private foldEvents (state: GameState) (events: Events) : GameState =
        EventResolver.foldEvents state events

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
                Ok (ActionResolution.Resolvable (fun _ -> [ SpellTrapSet (cardId, zoneIndex, FaceDown) ]))
            | SelectTarget (Target.SpellTrapZone zoneIndex) -> Error (InvalidSelectTarget (Target.SpellTrapZone zoneIndex))
            | other -> Error (ActionNotAvailable other)

    let private resolveSetNormalSpellTrap (cardId: CardId) (emptyZoneIndices: int list) : Result<ActionResolution, GameError> =
        match emptyZoneIndices with
        | [] -> Error NoEmptySpellTrapZone
        | [ zoneIndex ] -> Ok (ActionResolution.Resolvable (fun _ -> [ SpellTrapSet (cardId, zoneIndex, FaceDown) ]))
        | zoneIndices ->
            let zoneChoices = zoneIndices |> List.map (fun i -> SelectTarget (Target.SpellTrapZone i))

            Ok (
                ActionResolution.AwaitingInput (
                    zoneChoices,
                    buildSelectSpellTrapZoneContinueWith cardId zoneIndices
                )
            )

    let private buildActivateFromHandContinueWith
        (cardId: CardId)
        (zoneIndices: int list)
        : GameAction -> Result<ActionResolution, GameError> =
        fun action ->
            match action with
            | SelectTarget (Target.SpellTrapZone zoneIndex) when List.contains zoneIndex zoneIndices ->
                Ok (
                    ActionResolution.Resolvable (fun _ -> [
                        SpellTrapSet (cardId, zoneIndex, FaceUp)
                        Activated cardId
                    ])
                )
            | SelectTarget (Target.SpellTrapZone zoneIndex) -> Error (InvalidSelectTarget (Target.SpellTrapZone zoneIndex))
            | other -> Error (ActionNotAvailable other)

    let private resolveActivateFromHandIntoSpellTrapZone (cardId: CardId) (emptyZoneIndices: int list) : Result<ActionResolution, GameError> =
        match emptyZoneIndices with
        | [] -> Error NoEmptySpellTrapZone
        | [ zoneIndex ] ->
            Ok (
                ActionResolution.Resolvable (fun _ -> [
                    SpellTrapSet (cardId, zoneIndex, FaceUp)
                    Activated cardId
                ])
            )
        | zoneIndices ->
            let zoneChoices = zoneIndices |> List.map (fun i -> SelectTarget (Target.SpellTrapZone i))

            Ok (
                ActionResolution.AwaitingInput (
                    zoneChoices,
                    buildActivateFromHandContinueWith cardId zoneIndices
                )
            )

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
            let stateAt =
                withDamagePhase state attackerId target (DamageTiming.AfterDamageCalculation (flipped, destroyed))

            match flipped with
            | None ->
                runDamageTimingPipeline stateAt attackerId target (DamageTiming.End destroyed)
            | Some cardId ->
                let stateAfterFlip, paused = EventResolver.replayDeferredBattleFlip stateAt cardId

                if paused then
                    { stateAfterFlip with
                        Phase =
                            BattlePhase (
                                BattleStep.Damage (
                                    { attackerId = attackerId; target = target },
                                    DamageTiming.AfterDamageCalculation (flipped, destroyed)
                                )
                            ) }
                else
                    runDamageTimingPipeline
                        (restorePlayerTurnActivePlayer stateAfterFlip)
                        attackerId
                        target
                        (DamageTiming.End destroyed)

        | DamageTiming.End destroyed ->
            let stateAt = withDamagePhase state attackerId target (DamageTiming.End destroyed)

            let stateAfter =
                destroyed
                |> Array.fold (fun current cardId -> foldEvents current [ Destroyed cardId ]) stateAt
                |> checkLifePointGameOver

            { stateAfter with Phase = BattlePhase BattleStep.Battle }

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
                        | OpenOpportunityWindow when List.isEmpty idle.Chain && idle.GameOver.IsNone ->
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
                    Chain = []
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
                                && not (List.isEmpty stateAfterInput.Chain)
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
                                EventResolver.resolveEvent s (PhaseChanged (BattlePhase BattleStep.Battle))))
                        )
                    | _ -> Error (ActionNotAvailable action)
                | ChangePhase MainPhase2 ->
                    match state.Phase with
                    | BattlePhase BattleStep.Battle ->
                        Ok (
                            ChainController.openOpportunityWindow state (Some (fun s ->
                                EventResolver.resolveEvent s (PhaseChanged MainPhase2)))
                        )
                    | BattlePhase (BattleStep.Damage _) | BattlePhase BattleStep.Start | BattlePhase BattleStep.End ->
                        Error (ActionNotAvailable action)
                    | _ -> Error (ActionNotAvailable action)
                | ChangePhase EndPhase ->
                    match state.Phase with
                    | MainPhase1 | MainPhase2 | BattlePhase BattleStep.Battle ->
                        Ok (
                            ChainController.openOpportunityWindow state (Some (fun s ->
                                let afterTurnEnded = EventResolver.foldEvents s [ TurnEnded ]

                                if afterTurnEnded.GameOver.IsSome then
                                    afterTurnEnded
                                else
                                    let afterEndPhase = EventResolver.resolveEvent afterTurnEnded (PhaseChanged EndPhase)

                                    if afterEndPhase.GameOver.IsSome then
                                        afterEndPhase
                                    else
                                        let afterDraw = EventResolver.resolveEvent afterEndPhase (PhaseChanged DrawPhase)

                                        if afterDraw.GameOver.IsSome then
                                            afterDraw
                                        else
                                            EventResolver.resolveEvent afterDraw (PhaseChanged MainPhase1)))
                        )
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
