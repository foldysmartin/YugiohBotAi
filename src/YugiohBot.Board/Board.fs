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

    let private findInHand (state: BoardState) (cardId: CardId) =
        state.Zones
        |> Map.toList
        |> List.tryPick (fun (player, zones) ->
            zones.Hand
            |> List.tryFind (fun card -> card.id = cardId)
            |> Option.map (fun card -> player, zones, card))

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
        =
        match findFieldMonster state cardId with
        | None -> state
        | Some (player, zones, zoneIndex, monster) ->
            updateMonsterInZone state player zones zoneIndex (update monster)

    let private moveFieldCardToGraveyard (state: BoardState) (cardId: CardId) =
        match findFieldCardLocation state cardId with
        | None -> state
        | Some (player, zones, FieldZone.MonsterZone zoneIndex) ->
            match zones.MonsterZones.[zoneIndex] with
            | None -> state
            | Some monster ->
                let updatedMonsterZones =
                    zones.MonsterZones
                    |> List.mapi (fun index existing -> if index = zoneIndex then None else existing)

                updateZones
                    state
                    player
                    {
                        zones with
                            MonsterZones = updatedMonsterZones
                            Graveyard = monster.Card :: zones.Graveyard
                    }
        | Some (player, zones, FieldZone.SpellTrapZone zoneIndex) ->
            match zones.SpellTrapZones.[zoneIndex] with
            | None -> state
            | Some spellTrap ->
                let updatedSpellTrapZones =
                    zones.SpellTrapZones
                    |> List.mapi (fun index existing -> if index = zoneIndex then None else existing)

                updateZones
                    state
                    player
                    {
                        zones with
                            SpellTrapZones = updatedSpellTrapZones
                            Graveyard = spellTrap.Card :: zones.Graveyard
                    }
        | Some (player, zones, FieldSpellZone) ->
            match zones.FieldZone with
            | None -> state
            | Some fieldSpell ->
                updateZones
                    state
                    player
                    {
                        zones with
                            FieldZone = None
                            Graveyard = fieldSpell.Card :: zones.Graveyard
                    }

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
        | id :: rest when id = cardId -> List.rev rest
        | rev ->
            match List.tryFindIndex (fun id -> id = cardId) rev with
            | None -> chain
            | Some index ->
                rev
                |> List.indexed
                |> List.choose (fun (i, id) -> if i = index then None else Some id)
                |> List.rev

    let private placeMonsterFromHand
        (state: BoardState)
        (cardId: CardId)
        (zoneIndex: int)
        (position: Position)
        (consumeNormalSummon: bool)
        =
        match findInHand state cardId with
        | None -> state
        | Some (player, zones, card) ->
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

            updateZones state player updatedZones

    let private applyPhaseChanged (state: BoardState) (phase: Phase) =
        match phase with
        | DrawPhase ->
            let afterDraw = applyDrawn state state.PlayerTurn 1
            { afterDraw with Phase = DrawPhase }
        | EndPhase ->
            let nextPlayer = opponentOf state.PlayerTurn

            { state with
                Phase = EndPhase
                PlayerTurn = nextPlayer
                TurnNumber = state.TurnNumber + 1 }
        | _ -> { state with Phase = phase }

    let private applyOne (state: BoardState) (event: Event) : BoardState =
        match event with
        | Summoned (cardId, zoneIndex) ->
            placeMonsterFromHand state cardId zoneIndex FaceUpAttack true

        | SpecialSummoned (cardId, zoneIndex, position) ->
            placeMonsterFromHand state cardId zoneIndex position false

        | Event.Set (cardId, zoneIndex) ->
            placeMonsterFromHand state cardId zoneIndex FaceDownDefense true

        | FlipSummoned cardId ->
            match findFieldMonster state cardId with
            | None -> state
            | Some (player, zones, zoneIndex, monster) ->
                let updatedMonster = {
                    monster with
                        Position = FaceUpAttack
                        PositionChangedOnTurn = Some state.TurnNumber
                }

                updateMonsterInZone state player zones zoneIndex updatedMonster

        | Flipped cardId ->
            match findFieldMonster state cardId with
            | None -> state
            | Some (player, zones, zoneIndex, monster) ->
                let updatedMonster = { monster with Position = FaceUpDefense }
                updateMonsterInZone state player zones zoneIndex updatedMonster

        | ChangedPosition cardId ->
            match findFieldMonster state cardId with
            | None -> state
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

                updateMonsterInZone state player zones zoneIndex updatedMonster

        | DeclaredAttack (attackerCardId, _) ->
            match findFieldMonster state attackerCardId with
            | None -> state
            | Some (player, zones, zoneIndex, monster) ->
                let updated = { monster with AttackedOnTurn = Some state.TurnNumber }
                updateMonsterInZone state player zones zoneIndex updated

        | Tributed cardId ->
            moveFieldCardToGraveyard state cardId

        | LifePointsLost (player, amount) ->
            let current = state.LifePoints.[player]
            { state with LifePoints = state.LifePoints |> Map.add player (current - amount) }

        | LookedAtDeck (player, cardIds, _sourceCardId) ->
            let zones = state.Zones.[player]
            let count = List.length cardIds

            if count = 0 || List.length zones.Deck < count then
                state
            else
                let lookedCards, restDeck = List.splitAt count zones.Deck

                let newEntries =
                    lookedCards
                    |> List.map (fun card -> { card = card; scope = Private player })

                { updateZones state player { zones with Deck = restDeck } with
                    AdditionalVisibility = state.AdditionalVisibility @ newEntries }

        | PlacedOnDeckTop cardId ->
            match state.AdditionalVisibility |> List.tryFind (fun entry -> entry.card.id = cardId) with
            | None -> state
            | Some entry ->
                match entry.scope with
                | Public -> state
                | Private owner ->
                    let zones = state.Zones.[owner]

                    { updateZones state owner { zones with Deck = entry.card :: zones.Deck } with
                        AdditionalVisibility =
                            state.AdditionalVisibility
                            |> List.filter (fun e -> e.card.id <> cardId) }

        | Destroyed cardId ->
            moveFieldCardToGraveyard state cardId
            |> fun afterGy -> removeVisibilityForCard afterGy cardId

        | Drawn (player, count) ->
            applyDrawn state player count

        | Revealed cardId ->
            match findFieldCardData state cardId with
            | None -> state
            | Some (_, _, _, card) ->
                { state with
                    AdditionalVisibility =
                        state.AdditionalVisibility @ [ { card = card; scope = Public } ] }

        | Unrevealed cardId ->
            removeVisibilityForCard state cardId

        | ReturnedToHand cardId ->
            match findFieldMonster state cardId with
            | None -> state
            | Some (player, zones, zoneIndex, monster) ->
                let updatedMonsterZones =
                    zones.MonsterZones
                    |> List.mapi (fun index existing -> if index = zoneIndex then None else existing)

                updateZones
                    state
                    player
                    {
                        zones with
                            MonsterZones = updatedMonsterZones
                            Hand = zones.Hand @ [ monster.Card ]
                    }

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
                        Some (player, zones, index, fieldSpellTrap)
                    | _ -> None)
                |> List.tryPick id)
            |> function
            | None -> state
            | Some (player, zones, zoneIndex, fieldSpellTrap) ->
                let updatedSpellTrap = { fieldSpellTrap with EquippedTo = Some monsterCardId }

                let updatedSpellTrapZones =
                    zones.SpellTrapZones
                    |> List.mapi (fun index existing ->
                        if index = zoneIndex then
                            Some updatedSpellTrap
                        else
                            existing)

                updateZones state player { zones with SpellTrapZones = updatedSpellTrapZones }

        | SpellTrapSet (cardId, zoneIndex, position) ->
            match findInHand state cardId with
            | None -> state
            | Some (player, zones, card) ->
                let fieldSpellTrap = fieldSpellTrapFromPosition card position state.TurnNumber

                let updatedSpellTrapZones =
                    zones.SpellTrapZones
                    |> List.mapi (fun index existing ->
                        if index = zoneIndex then
                            Some fieldSpellTrap
                        else
                            existing)

                updateZones
                    state
                    player
                    {
                        removeCardFromHand zones cardId with
                            SpellTrapZones = updatedSpellTrapZones
                    }

        | FieldSpellSet (cardId, position) ->
            match findInHand state cardId with
            | None -> state
            | Some (player, zones, card) ->
                let fieldSpellTrap = fieldSpellTrapFromPosition card position state.TurnNumber

                updateZones
                    state
                    player
                    {
                        removeCardFromHand zones cardId with
                            FieldZone = Some fieldSpellTrap
                    }

        | Activated cardId ->
            match findFieldCardLocation state cardId with
            | Some (player, zones, FieldZone.SpellTrapZone zoneIndex) ->
                match zones.SpellTrapZones.[zoneIndex] with
                | None -> state
                | Some spellTrap ->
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

                    let afterFaceUp =
                        updateZones state player { zones with SpellTrapZones = updatedSpellTrapZones }

                    { afterFaceUp with Chain = afterFaceUp.Chain @ [ cardId ] }
            | Some (player, zones, FieldSpellZone) ->
                match zones.FieldZone with
                | None -> state
                | Some fieldSpell ->
                    let updatedFieldSpell =
                        fieldSpellTrapFaceUp
                            fieldSpell.Card
                            fieldSpell.SetOnTurn
                            fieldSpell.EquippedTo
                            (Some state.TurnNumber)

                    let afterFaceUp =
                        updateZones state player { zones with FieldZone = Some updatedFieldSpell }

                    { afterFaceUp with Chain = afterFaceUp.Chain @ [ cardId ] }
            | _ -> state

        | Resolved cardId ->
            { state with Chain = removeResolvedLink state.Chain cardId }

        | PhaseChanged phase ->
            applyPhaseChanged state phase

        | GameOver (winner, reason) ->
            { state with GameOver = Some (winner, reason) }

    let apply (state: BoardState) (events: Events) : BoardState =
        List.fold applyOne state events
