module internal StepHelpers

open YugiohBot.Cards
open YugiohBot.Board
open YugiohBot.ValueObjects
open YugiohBot.Duel
open YugiohBot.CardEffects
open YugiohBot.CardEffects.Filters
open YugiohBot.CardEffects.Monster
open YugiohBot.CardEffects.Targeting
open YugiohBot.CardEffects.Spell
open YugiohBot.GameLoop
open YugiohBot.RandomPlayer

type private FieldMonster = Board.FieldMonster
type private FieldSpellTrap = Board.FieldSpellTrap
type private PlayerZones = Board.PlayerZones

let mutable private cardRegistry: Map<string, CardId> = Map.empty
let mutable private cardBag: Map<CardId, Card> = Map.empty

let resetCardRegistry () =
    cardRegistry <- Map.empty
    cardBag <- Map.empty

let rememberCard (card: Card) =
    cardBag <- cardBag |> Map.add card.Data.id card

let registerCard (name: string) (cardId: CardId) =
    cardRegistry <- cardRegistry |> Map.add name cardId

let lookupCardId (name: string) : CardId =
    match cardRegistry |> Map.tryFind name with
    | Some cardId -> cardId
    | None -> failwith $"Unknown card name: {name}"

let opponentOf = function
    | Player1 -> Player2
    | Player2 -> Player1

let testModificationSource = System.Guid "00000000-0000-0000-0000-000000000001"

let modificationsFromShorthand attackModifier defenseModifier : Modification list =
    [
        if attackModifier > 0 then
            yield AttackIncrease (attackModifier, testModificationSource)
        elif attackModifier < 0 then
            yield AttackDecrease (-attackModifier, testModificationSource)
        if defenseModifier > 0 then
            yield DefenseIncrease (defenseModifier, testModificationSource)
        elif defenseModifier < 0 then
            yield DefenseDecrease (-defenseModifier, testModificationSource)
    ]

let parsePlayer (name: string) : PlayerId =
    match name.Trim().ToLowerInvariant() with
    | "1" | "player 1" | "player1" -> Player1
    | "2" | "player 2" | "player2" -> Player2
    | _ -> failwith $"Unknown player: {name}"

let parsePlayerOrRole (name: string) (state: DuelState) : PlayerId =
    match name.Trim().ToLowerInvariant() with
    | "active player" -> Duel.answeringPlayer state
    | "opponent" -> opponentOf (Duel.answeringPlayer state)
    | other -> parsePlayer other

let vanillaMonster name attack defense level monsterType attribute : Card =
    let card = create name level attack defense monsterType attribute |> build
    registerCard name card.Data.id
    rememberCard card
    card

let makeDeck (prefix: string) (count: int) : Card list =
    List.init count (fun i ->
        let name = $"{prefix}{i}"
        vanillaMonster name 100 100 1 Warrior Earth)

let playerZones (state: DuelState) (player: PlayerId) : Board.PlayerZones =
    PlayerPair.get player state.Board.Zones

let setPlayerZones (state: DuelState) (player: PlayerId) (zones: Board.PlayerZones) : Board.BoardState =
    { state.Board with
        Zones = PlayerPair.set player zones state.Board.Zones }

let setPlayerLifePoints (state: DuelState) (player: PlayerId) (lifePoints: int) : Board.BoardState =
    { state.Board with
        LifePoints = PlayerPair.set player lifePoints state.Board.LifePoints }

let deckCount (state: DuelState) (player: PlayerId) : int =
    (playerZones state player).Deck.Length

let handCount (state: DuelState) (player: PlayerId) : int =
    (playerZones state player).Hand.Length

/// <summary>Reads a zone slot; a fixture asking for an invalid index is a test bug, so it fails loudly.</summary>
let zoneSlot (zoneIndex: int) (row: ZoneRow<'T>) : 'T option =
    match ZoneRow.item zoneIndex row with
    | Ok slot -> slot
    | Error error -> failwith $"Invalid zone index in fixture: {error}"

/// <summary>Builds a positive number; a fixture asking for zero or less is a test bug, so it fails loudly.</summary>
let positive (n: int) : Positive<int> =
    Positive.tryCreate n |> Result.defaultWith (fun error -> failwithf "%A" error)

/// <summary>Replaces a zone slot; a fixture asking for an invalid index is a test bug, so it fails loudly.</summary>
let withZoneSlot (zoneIndex: int) (slot: 'T option) (row: ZoneRow<'T>) : ZoneRow<'T> =
    match ZoneRow.updateAt zoneIndex slot row with
    | Ok updated -> updated
    | Error error -> failwith $"Invalid zone index in fixture: {error}"

let buildMonsterZones () : ZoneRow<Board.FieldMonster> = ZoneRow.empty

let defaultLifePoints: PlayerPair<int> =
    { Player1 = 8000; Player2 = 8000 }

let private fixtureRng = System.Random(0)

let private rememberCards (cards: Card list) =
    cards |> List.iter rememberCard

let private emptyPlayerZones : Board.PlayerZones =
    { Deck = []
      Hand = []
      MonsterZones = buildMonsterZones ()
      SpellTrapZones = ZoneRow.empty
      FieldZone = None
      Graveyard = []
      NormalSummonOnTurn = None }

let private playerZonesFromCards (deck: Card list) (hand: Card list) : Board.PlayerZones =
    rememberCards deck
    rememberCards hand
    { emptyPlayerZones with
        Deck = CardDataProjection.ofCardList deck
        Hand = CardDataProjection.ofCardList hand }

let private cardDataById (zones: PlayerPair<Board.PlayerZones>) (visibility: Board.AdditionalVisibility list) : Map<CardId, CardData> =
    let addData map (data: CardData) = Map.add data.id data map

    let fromZones =
        zones
        |> PlayerPair.toList
        |> List.fold
            (fun map (_, playerZones) ->
                let map = playerZones.Deck |> List.fold addData map
                let map = playerZones.Hand |> List.fold addData map
                let map = playerZones.Graveyard |> List.fold addData map

                let map =
                    playerZones.MonsterZones
                    |> ZoneRow.choose Some
                    |> List.fold (fun m monster -> addData m monster.Card) map

                let map =
                    playerZones.SpellTrapZones
                    |> ZoneRow.choose Some
                    |> List.fold (fun m spellTrap -> addData m spellTrap.Card) map

                match playerZones.FieldZone with
                | Some fieldSpell -> addData map fieldSpell.Card
                | None -> map)
            Map.empty

    visibility |> List.fold (fun map entry -> addData map entry.card) fromZones

let private cardsFromExistingEffects (state: DuelState) (zones: PlayerPair<Board.PlayerZones>) : Card list =
    let dataById = cardDataById zones state.Board.AdditionalVisibility

    state.Effects
    |> Map.toList
    |> List.choose (fun (cardId, effects) ->
        match Map.tryFind cardId dataById with
        | Some data -> Some { Data = data; Effects = effects }
        | None -> None)

let private rebindFixtureBoard
    (state: DuelState)
    (board: Board.BoardState)
    (answeringPlayer: PlayerId)
    : DuelState =
    let board =
        Board.create
            board.PlayerTurn
            board.TurnNumber
            board.Phase
            board.Zones
            board.LifePoints
        |> fun created ->
            {
                created with
                    GameOver = board.GameOver
                    Chain = board.Chain
                    AdditionalVisibility = board.AdditionalVisibility
            }

    let skeleton =
        {
            Board = board
            RecentEvents = state.RecentEvents
            AnsweringPlayer = answeringPlayer
            PendingResolution = state.PendingResolution
            Chain = state.Chain
            Effects = Map.empty
        }

    let allCards =
        cardsFromExistingEffects state board.Zones
        |> List.fold (fun map card -> Map.add card.Data.id card map) cardBag
        |> Map.toList
        |> List.map snd

    match Duel.createOnGoingGame fixtureRng allCards [] skeleton with
    | Ok rebound -> rebound
    | Error error -> failwith $"createOnGoingGame fixture rebind failed: {error}"

let private rebindFixtureState (state: DuelState) (zones: PlayerPair<Board.PlayerZones>) : DuelState =
    rebindFixtureBoard state { state.Board with Zones = zones } state.AnsweringPlayer

/// Rebinds after replacing one player's zones; the other player's zones are untouched.
let withUpdatedZones (state: DuelState) (updatedZones: Board.PlayerZones) (player: PlayerId) : DuelState =
    rebindFixtureState state (PlayerPair.set player updatedZones state.Board.Zones)

let withUpdatedBoard (state: DuelState) (board: Board.BoardState) : DuelState =
    rebindFixtureBoard state board state.AnsweringPlayer

let withUpdatedBoardAndAnsweringPlayer
    (state: DuelState)
    (board: Board.BoardState)
    (answeringPlayer: PlayerId)
    : DuelState =
    rebindFixtureBoard state board answeringPlayer

let buildMainPhase1State
    (activePlayer: PlayerId)
    (turnNumber: int)
    (p1Deck: Card list)
    (p1Hand: Card list)
    (p2Deck: Card list)
    (p2Hand: Card list)
    : DuelState =
    let zones: PlayerPair<Board.PlayerZones> =
        { Player1 = playerZonesFromCards p1Deck p1Hand
          Player2 = playerZonesFromCards p2Deck p2Hand }

    let board =
        Board.create
            activePlayer
            (positive turnNumber)
            MainPhase1
            zones
            defaultLifePoints

    let initial = DuelStateAccess.createInitial board Map.empty activePlayer []
    rebindFixtureState initial zones

let buildZones (activePlayer: PlayerId) (deck: Card list) (hand: Card list) : PlayerPair<Board.PlayerZones> =
    let active = playerZonesFromCards deck hand

    match activePlayer with
    | Player1 -> { Player1 = active; Player2 = emptyPlayerZones }
    | Player2 -> { Player1 = emptyPlayerZones; Player2 = active }

let setBattlePhase (turnNumber: int) (state: DuelState) : DuelState =
    withUpdatedBoard
        state
        { state.Board with
            Phase = BattlePhase BattleStep.Battle
            TurnNumber = positive turnNumber }

let findHandCardByName (state: DuelState) (player: PlayerId) (name: string) : Card =
    (playerZones state player).Hand
    |> List.find (fun data ->
        match data.info with
        | CardInfo.Monster (cardName, _, _, _, _, _) -> cardName = name
        | CardInfo.Spell (cardName, _) | CardInfo.Trap (cardName, _) -> cardName = name)
    |> fun data -> DuelStateAccess.requireCard state data

let addMonsterToHand (state: DuelState) (player: PlayerId) (name: string) : DuelState =
    let card = vanillaMonster name 100 100 1 Warrior Earth
    registerCard name card.Data.id
    let zones = (playerZones state player)

    withUpdatedZones state { zones with Hand = card.Data :: zones.Hand } player

let placeMonsterInZoneWithStatsAndFlags
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (atk: int)
    (def: int)
    (summonedOnTurn: int)
    (positionChangedOnTurn: int option)
    : DuelState =
    let card = vanillaMonster name atk def 1 Warrior Earth
    registerCard name card.Data.id

    let fieldMonster: FieldMonster = {
        Card = card.Data
        Position = position
        SummonedOnTurn = summonedOnTurn
        PositionChangedOnTurn = positionChangedOnTurn
        AttackedOnTurn = None
        Modifications = []
    }

    let zones = (playerZones state player)

    let updatedMonsterZones =
        zones.MonsterZones
        |> withZoneSlot zoneIndex (Some fieldMonster)

    withUpdatedZones state { zones with MonsterZones = updatedMonsterZones } player

let placeMonsterInZoneWithStats
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (atk: int)
    (def: int)
    (summonedOnTurn: int)
    : DuelState =
    placeMonsterInZoneWithStatsAndFlags state player zoneIndex position name atk def summonedOnTurn None

let placeMonsterInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (summonedOnTurn: int)
    : DuelState =
    placeMonsterInZoneWithStats state player zoneIndex position name 100 100 summonedOnTurn

let placeMonsterWithModifiers
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (atk: int)
    (def: int)
    (attackModifier: int)
    (defenseModifier: int)
    (summonedOnTurn: int)
    : DuelState =
    let card = vanillaMonster name atk def 1 Warrior Earth
    registerCard name card.Data.id

    let fieldMonster: FieldMonster = {
        Card = card.Data
        Position = position
        SummonedOnTurn = summonedOnTurn
        PositionChangedOnTurn = None
        AttackedOnTurn = None
        Modifications = modificationsFromShorthand attackModifier defenseModifier
    }

    let zones = (playerZones state player)

    let updatedMonsterZones =
        zones.MonsterZones
        |> withZoneSlot zoneIndex (Some fieldMonster)

    withUpdatedZones state { zones with MonsterZones = updatedMonsterZones } player

let effectiveMonsterStats (state: DuelState) (player: PlayerId) (zoneIndex: int) : int * int =
    match zoneSlot zoneIndex (playerZones state player).MonsterZones with
    | None -> failwith $"No monster in player {player} zone {zoneIndex}"
    | Some monster -> BoardQueries.monsterStats monster

let monsterZoneAt (state: DuelState) (player: PlayerId) (zoneIndex: int) : Board.FieldMonster option =
    match ZoneRow.item zoneIndex (playerZones state player).MonsterZones with
    | Ok slot -> slot
    | Error _ -> None

let cardIdFromActivePlayerMonsterZone (state: DuelState) (zoneIndex: int) : CardId option =
    monsterZoneAt state (Duel.answeringPlayer state) zoneIndex
    |> Option.map (fun fieldMonster -> fieldMonster.Card.id)

let cardIdForMonsterZoneAction (state: DuelState) (zoneIndex: int) : CardId =
    match cardIdFromActivePlayerMonsterZone state zoneIndex with
    | Some cardId -> cardId
    | None -> System.Guid.NewGuid()

let flipSummonForZone (state: DuelState) (zoneIndex: int) : Action =
    FlipSummon (cardIdForMonsterZoneAction state zoneIndex)

let changePositionForZone (state: DuelState) (zoneIndex: int) : Action =
    ChangePosition (cardIdForMonsterZoneAction state zoneIndex)

let attackFromZone (state: DuelState) (zoneIndex: int) (target: AttackTarget) : Action =
    Attack (cardIdForMonsterZoneAction state zoneIndex, target)

let endTurn = EnterEndPhase
let enterBattlePhase = EnterBattlePhase
let enterMainPhase2 = EnterMainPhase2

let setDamagePhase
    (state: DuelState)
    (attackerZoneIndex: int)
    (target: AttackTarget)
    (timing: DamageTiming)
    : DuelState =
    match monsterZoneAt state (Duel.answeringPlayer state) attackerZoneIndex with
    | None -> failwith $"No attacker in zone {attackerZoneIndex}"
    | Some attacker ->
        let context = {
            attackerId = attacker.Card.id
            target = target
        }

        withUpdatedBoard
            state
            { state.Board with Phase = BattlePhase (Damage (context, timing)) }

let selectTargetCardActionCount (state: DuelState) =
    Duel.actions state
    |> List.filter (function
        | SelectTarget (Target.Card _) -> true
        | _ -> false)
    |> List.length

let placeFaceDownMonster state player zoneIndex name summonedOnTurn =
    placeMonsterInZone state player zoneIndex FaceDownDefense name summonedOnTurn

let placeFaceUpAttack state player zoneIndex name summonedOnTurn =
    placeMonsterInZone state player zoneIndex FaceUpAttack name summonedOnTurn

let monsterZonePosition (state: DuelState) (player: PlayerId) (zoneIndex: int) : Position option =
    monsterZoneAt state player zoneIndex |> Option.map (fun m -> m.Position)

let monsterCardWithLevel name attack defense level : Card =
    vanillaMonster name attack defense level Warrior Earth

let monsterCardWithType name attack defense level monsterType : Card =
    vanillaMonster name attack defense level monsterType Earth

let monsterCardWithTypeAndAttribute name attack defense level monsterType attribute : Card =
    vanillaMonster name attack defense level monsterType attribute

let private catalogDefinition (key: string) : CardDefinition =
    Cards.all |> List.find (fun definition -> CardDefinition.key definition = key)

let private withDisplayName (displayName: string) (card: Card) : Card =
    registerCard displayName card.Data.id

    let updated =
        match card.Data.info with
        | CardInfo.Monster (_, attack, defense, level, monsterType, attribute) ->
            { card with
                Data =
                    { card.Data with
                        info = CardInfo.Monster (displayName, attack, defense, level, monsterType, attribute) } }
        | CardInfo.Spell (_, spellType) ->
            { card with
                Data = { card.Data with info = CardInfo.Spell (displayName, spellType) } }
        | CardInfo.Trap (_, trapType) ->
            { card with
                Data = { card.Data with info = CardInfo.Trap (displayName, trapType) } }

    rememberCard updated
    updated

let catalogCard (key: string) (displayName: string) : Card =
    catalogDefinition key |> Cards.instantiate |> withDisplayName displayName

let bladeflyCard (name: string) : Card =
    catalogCard "Bladefly" name

let cocoonOfEvolutionCard (name: string) : Card =
    catalogCard "CocoonOfEvolution" name

let buffFlipLookReorderCard (name: string) : Card =
    create "BuffFlipLookReorder" 2 600 350 Insect Wind
    |> withBuff (hasAttribute Wind) (IncreaseAttack 500)
    |> withFlip (lookReorder 5)
    |> build
    |> withDisplayName name

let selfReturnerCard (name: string) : Card =
    create "Self Returner" 2 500 500 Warrior Earth
    |> withFlip (returnOneMatching (Field.allOf [ self; Field.faceUp ]))
    |> build
    |> withDisplayName name

/// <summary>
/// Test-only monster whose <c>TurnEnded</c> trigger returns AwaitingInput (illegal post-TurnEnded contract).
/// </summary>
let testIllegalTurnEndedMonster (name: string) : Card =
    create name 2 500 500 Warrior Earth
    |> withTrigger TurnEnd (fun _cardId _state ->
        Ok (
            ActionResolution.AwaitingInput (
                [ Pass ],
                fun _ -> Ok (ActionResolution.Resolvable (fun _ -> []))
            )
        ))
    |> build
    |> withDisplayName name

let blueMedicineCard (name: string) : Card =
    catalogCard "BlueMedicine" name

let mooyanCurryCard (name: string) : Card =
    catalogCard "MooyanCurry" name

let machineConversionFactoryCard (name: string) : Card =
    catalogCard "MachineConversionFactory" name

let forestCard (name: string) : Card =
    catalogCard "Forest" name

let wastelandCard (name: string) : Card =
    catalogCard "Wasteland" name

let powerOfKaishinCard (name: string) : Card =
    catalogCard "PowerOfKaishin" name

let raiseBodyHeatCard (name: string) : Card =
    catalogCard "RaiseBodyHeat" name

let silverBowAndArrowCard (name: string) : Card =
    catalogCard "SilverBowAndArrow" name

let swordOfDarkDestructionCard (name: string) : Card =
    catalogCard "SwordOfDarkDestruction" name

let justDessertsCard (name: string) : Card =
    catalogCard "JustDesserts" name

/// <summary>
/// Test-only Normal Trap: on resolve looks at the controller's deck via
/// <see cref="M:YugiohBot.CardEffects.Targeting.lookReorder"/> and pauses for reorder
/// (LookedAtDeck follow-up is local; monsters get that from the flip layer).
/// It goes to the graveyard as it resolves; if a chain link already destroyed it, it still resolves from there.
/// </summary>
let deckPeekTrapCard (name: string) (lookCount: int) : Card =
    let baseCard = Trap.Normal.create name |> Trap.Normal.build
    let cardId = baseCard.Data.id

    let rec buildPlaceDeckContinueWith
        (remainingLooked: CardData list)
        (placedSoFar: CardId list)
        : Action -> Result<ActionResolution, DuelError> =
        fun action ->
            match action with
            | SelectTarget (Target.Card selectedId) ->
                if not (remainingLooked |> List.exists (fun card -> card.id = selectedId)) then
                    Error (InvalidSelectTarget (Target.Card selectedId))
                else
                    let remainingAfter =
                        remainingLooked |> List.filter (fun card -> card.id <> selectedId)

                    let placedAfter = placedSoFar @ [ selectedId ]

                    if List.isEmpty remainingAfter then
                        Ok (
                            ActionResolution.Resolvable (fun _ ->
                                placedAfter |> List.map PlacedOnDeckTop)
                        )
                    else
                        let choices =
                            remainingAfter |> List.map (fun card -> SelectTarget (Target.Card card.id))

                        Ok (
                            ActionResolution.AwaitingInput (
                                choices,
                                buildPlaceDeckContinueWith remainingAfter placedAfter
                            )
                        )
            | other -> Error (ActionNotAvailable other)

    let awaitReorderFromVisibility (state: Board.BoardState) : ActionResolution =
        let looked =
            state.AdditionalVisibility
            |> List.choose (fun entry ->
                match entry.scope with
                | Private _ -> Some entry.card
                | Public -> None)

        if List.isEmpty looked then
            ActionResolution.Resolvable (fun _ -> [])
        else
            ActionResolution.AwaitingInput (
                looked |> List.map (fun card -> SelectTarget (Target.Card card.id)),
                buildPlaceDeckContinueWith looked []
            )

    let card = {
        baseCard with
            Effects =
                { baseCard.Effects with
                    triggerEffect =
                        fun state event ->
                            match event with
                            | Activated (activatedId, _, _) when activatedId = cardId ->
                                match lookReorder lookCount cardId state with
                                | Ok (ActionResolution.Resolvable lookEvents) ->
                                    ActionResolution.Resolvable (fun resolveState ->
                                        match BoardQueries.findCardLocation resolveState cardId with
                                        | Some (BoardQueries.OnField _) -> Destroyed cardId :: lookEvents resolveState
                                        | _ -> lookEvents resolveState)
                                | Ok other -> other
                                | Error _ -> ActionResolution.Resolvable (fun _ -> [ Destroyed cardId ])
                            | LookedAtDeck (player, _, sourceCardId) when
                                sourceCardId = cardId
                                && match BoardQueries.findCardLocation state cardId with
                                   | Some (BoardQueries.OnField (owner, _)) -> owner = player
                                   | Some (BoardQueries.InGraveyard owner) -> owner = player
                                   | _ -> false
                                ->
                                awaitReorderFromVisibility state
                            | _ -> ActionResolution.Resolvable (fun _ -> []) }
    }

    registerCard name card.Data.id
    rememberCard card
    card

/// <summary>Test-only Normal Trap: destroys a named monster (via card registry) then itself.</summary>
let testDestroyTrapCard (name: string) (targetMonsterName: string) : Card =
    let baseCard = Trap.Normal.create name |> Trap.Normal.build
    let cardId = baseCard.Data.id

    let card = {
        baseCard with
            Effects =
                { baseCard.Effects with
                    triggerEffect =
                        fun _state event ->
                            match event with
                            | Activated (activatedId, _, _) when activatedId = cardId ->
                                ActionResolution.Resolvable (fun _ ->
                                    [
                                        Destroyed (lookupCardId targetMonsterName)
                                        Destroyed cardId
                                    ])
                            | _ -> ActionResolution.Resolvable (fun _ -> []) }
    }

    registerCard name card.Data.id
    rememberCard card
    card

/// <summary>Test-only Normal Trap: flips a named face-down monster face-up, then destroys itself.</summary>
let testRevealTrapCard (name: string) (targetMonsterName: string) : Card =
    let baseCard = Trap.Normal.create name |> Trap.Normal.build
    let cardId = baseCard.Data.id

    let card = {
        baseCard with
            Effects =
                { baseCard.Effects with
                    triggerEffect =
                        fun _state event ->
                            match event with
                            | Activated (activatedId, _, _) when activatedId = cardId ->
                                ActionResolution.Resolvable (fun _ ->
                                    [
                                        Flipped (lookupCardId targetMonsterName)
                                        Destroyed cardId
                                    ])
                            | _ -> ActionResolution.Resolvable (fun _ -> []) }
    }

    registerCard name card.Data.id
    rememberCard card
    card

let private registerTestCard (name: string) (card: Card) : Card =
    registerCard name card.Data.id
    rememberCard card
    card

let private withTestEffects (name: string) (withEffects: CardId -> CardEffects -> CardEffects) (baseCard: Card) : Card =
    registerTestCard name { baseCard with Effects = withEffects baseCard.Data.id baseCard.Effects }

let private destroySelfWhen (reactsTo: CardId -> Event -> bool) (cardId: CardId) (effects: CardEffects) : CardEffects =
    { effects with
        triggerEffect =
            fun _state event ->
                if reactsTo cardId event then
                    ActionResolution.Resolvable (fun _ -> [ Destroyed cardId ])
                else
                    ActionResolution.Resolvable (fun _ -> []) }

let private destroySelfFromContinuousEffect (cardId: CardId) (effects: CardEffects) : CardEffects =
    { effects with continuousEffect = fun _state -> ActionResolution.Resolvable (fun _ -> [ Destroyed cardId ]) }

/// <summary>Test-only monster that destroys itself when another card is flipped face-up (Flipped or FlipSummoned).</summary>
let testSelfDestructsOnAnyFlipMonster (name: string) : Card =
    let isAnotherCardFlipped (selfId: CardId) (event: Event) =
        match event with
        | Flipped flippedId
        | FlipSummoned flippedId -> flippedId <> selfId
        | _ -> false

    create name 1 100 100 Warrior Earth
    |> build
    |> withTestEffects name (destroySelfWhen isAnotherCardFlipped)

/// <summary>Test-only monster that destroys itself if a trigger ever sees <c>EnterBattlePhaseStart</c>.</summary>
let testSelfDestructsOnBattlePhaseStartMonster (name: string) : Card =
    let isBattlePhaseStart (_selfId: CardId) (event: Event) = event = EnterBattlePhaseStart

    create name 1 100 100 Warrior Earth
    |> build
    |> withTestEffects name (destroySelfWhen isBattlePhaseStart)

/// <summary>Test-only monster whose <c>TurnEnded</c> trigger flips the named monster face-up.</summary>
let testFlipsMonsterAtTurnEndMonster (name: string) (targetMonsterName: string) : Card =
    create name 2 500 500 Warrior Earth
    |> withTrigger TurnEnd (fun _cardId _state ->
        Ok (ActionResolution.Resolvable (fun _ -> [ Flipped (lookupCardId targetMonsterName) ])))
    |> build
    |> registerTestCard name

/// <summary>Test-only monster whose continuous effect destroys itself whenever it is applied.</summary>
let testSelfDestructsOnContinuousEffectMonster (name: string) : Card =
    create name 1 100 100 Warrior Earth
    |> build
    |> withTestEffects name destroySelfFromContinuousEffect

/// <summary>Test-only Normal Trap whose continuous effect destroys itself whenever it is applied.</summary>
let testSelfDestructsOnContinuousEffectTrap (name: string) : Card =
    Trap.Normal.create name
    |> Trap.Normal.build
    |> withTestEffects name destroySelfFromContinuousEffect

/// <summary>Test-only Field Spell whose continuous effect destroys itself whenever it is applied.</summary>
let testSelfDestructsOnContinuousEffectFieldSpell (name: string) : Card =
    Spell.Field.create name
    |> Spell.Field.build
    |> withTestEffects name destroySelfFromContinuousEffect

/// <summary>Test-only Field Spell whose activation condition is never met.</summary>
let testNeverActivatableFieldSpell (name: string) : Card =
    Spell.Field.create name
    |> Spell.Field.build
    |> withTestEffects name (fun _ effects -> { effects with canActivate = fun _ -> false })

/// <summary>Test-only Equip Spell with no buff, so only the base equip activation rules apply.</summary>
let testEquipSpellWithNoEffect (name: string) : Card =
    Spell.Equip.create name
    |> Spell.Equip.build
    |> registerTestCard name

/// <summary>Field target filter named in a destroy-on-flip step: face-up, face-down, or face-up or own.</summary>
let flipDestroyTargets (targets: string) : FieldTargetFilter =
    match targets with
    | "face-up" -> Filters.Field.faceUp
    | "face-down" -> Filters.Field.faceDown
    | "face-up or own" -> Filters.Field.anyOf [ Filters.Field.faceUp; Filters.Field.controlledByActivePlayer ]
    | other -> failwith $"Unknown destroy-on-flip targets: {other}"

/// <summary>Test-only flip monster that destroys one card chosen from <paramref name="targets"/>.</summary>
let testDestroysOneMatchingCardOnFlipMonster (name: string) (targets: FieldTargetFilter) : Card =
    create name 2 500 500 Warrior Earth
    |> withFlip (destroyOneMatching None targets)
    |> build
    |> registerTestCard name

let private findSpellCatalogKey (name: string) : string option =
    Cards.all
    |> List.tryPick (function
        | CardDefinition.Spell spell when spell.Key = name || spell.Name = name -> Some spell.Key
        | _ -> None)

let private findTrapCatalogKey (name: string) : string option =
    Cards.all
    |> List.tryPick (function
        | CardDefinition.Trap trap when trap.Key = name || trap.Name = name -> Some trap.Key
        | _ -> None)

let private fieldSpellCatalogKey (name: string) : string option =
    match findSpellCatalogKey name with
    | Some key ->
        match Cards.all |> List.tryFind (fun definition -> CardDefinition.key definition = key) with
        | Some (CardDefinition.Spell spell) when spell.SpellType = Field -> Some key
        | _ -> None
    | None ->
        if name.Contains "Wasteland" then Some "Wasteland"
        elif name.Contains "Forest" || name = "OldField" || name = "ReplacementField" then Some "Forest"
        else None

let equipCard (name: string) : Card =
    match findSpellCatalogKey name with
    | Some key -> catalogCard key name
    | None -> machineConversionFactoryCard name

let spellCardForHand (name: string) : Card =
    match findSpellCatalogKey name with
    | Some key -> catalogCard key name
    | None ->
        match name with
        | "BlueMed" -> blueMedicineCard name
        | "Equip With No Effect" -> testEquipSpellWithNoEffect name
        | _ -> failwith $"Unknown spell name for hand: {name}"

let trapCardForHand (name: string) : Card =
    match findTrapCatalogKey name with
    | Some key -> catalogCard key name
    | None ->
        match name with
        | "Deck Peek" -> deckPeekTrapCard name 5
        | _ -> justDessertsCard name

let normalSpellCard (name: string) : Card =
    blueMedicineCard name

let fieldSpellCard (name: string) : Card =
    match fieldSpellCatalogKey name with
    | Some key -> catalogCard key name
    | None -> forestCard name

let placeTypedMonsterInZoneWithStats
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (atk: int)
    (def: int)
    (level: int)
    (monsterType: MonsterType)
    (summonedOnTurn: int)
    : DuelState =
    let card = monsterCardWithType name atk def level monsterType
    registerCard name card.Data.id

    let fieldMonster: FieldMonster = {
        Card = card.Data
        Position = position
        SummonedOnTurn = summonedOnTurn
        PositionChangedOnTurn = None
        AttackedOnTurn = None
        Modifications = []
    }

    let zones = (playerZones state player)

    let updatedMonsterZones =
        zones.MonsterZones
        |> withZoneSlot zoneIndex (Some fieldMonster)

    withUpdatedZones state { zones with MonsterZones = updatedMonsterZones } player

let placeBeastMonsterInZoneWithStats
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (atk: int)
    (def: int)
    (summonedOnTurn: int)
    : DuelState =
    placeTypedMonsterInZoneWithStats state player zoneIndex position name atk def 1 Beast summonedOnTurn

let addLevelMonsterToHand (state: DuelState) (player: PlayerId) (name: string) (level: int) : DuelState =
    let card = monsterCardWithLevel name 100 100 level
    let zones = (playerZones state player)

    withUpdatedZones state { zones with Hand = card.Data :: zones.Hand } player

let hasNormalSummonStarter (state: DuelState) (cardId: CardId) =
    Duel.actions state |> List.contains (NormalSummon cardId)

let hasSetMonsterStarter (state: DuelState) (cardId: CardId) =
    Duel.actions state |> List.contains (Action.Set cardId)

let hasTributeChoice (state: DuelState) (cardId: CardId) =
    Duel.actions state |> List.contains (SelectTarget (Target.Card cardId))

let hasSelectZoneChoice (state: DuelState) (zoneIndex: int) =
    Duel.actions state |> List.contains (SelectTarget (Target.MonsterZone zoneIndex))

let hasSelectPlayerChoice (state: DuelState) (player: PlayerId) =
    Duel.actions state |> List.contains (SelectTarget (Target.Player player))

let hasSelectEquipTargetChoice (state: DuelState) (monsterName: string) =
    let monsterCardId = lookupCardId monsterName
    Duel.actions state |> List.contains (SelectTarget (Card monsterCardId))

let isEquippedTo (state: DuelState) (equipName: string) (monsterName: string) =
    let equipCardId = lookupCardId equipName
    let monsterCardId = lookupCardId monsterName

    match BoardQueries.equippedTo state.Board equipCardId with
    | Some equippedMonsterId -> equippedMonsterId = monsterCardId
    | None -> false

let remapModificationSource (newSource: CardId) modification =
    match modification with
    | AttackIncrease (amount, source) when source = testModificationSource ->
        AttackIncrease (amount, newSource)
    | AttackDecrease (amount, source) when source = testModificationSource ->
        AttackDecrease (amount, newSource)
    | DefenseIncrease (amount, source) when source = testModificationSource ->
        DefenseIncrease (amount, newSource)
    | DefenseDecrease (amount, source) when source = testModificationSource ->
        DefenseDecrease (amount, newSource)
    | SwapAttackAndDefense source when source = testModificationSource ->
        SwapAttackAndDefense newSource
    | OriginalAttackDefense (attack, defense, source) when source = testModificationSource ->
        OriginalAttackDefense (attack, defense, newSource)
    | other -> other

let appendModificationsToMonsterInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (modifications: Modification list)
    : DuelState =
    match zoneSlot zoneIndex (playerZones state player).MonsterZones with
    | None -> failwith $"Expected a monster in zone {zoneIndex}"
    | Some monster ->
        let zones = (playerZones state player)

        let updatedMonster: FieldMonster = {
            monster with
                Modifications = monster.Modifications @ modifications
        }

        let updatedMonsterZones =
            zones.MonsterZones
            |> withZoneSlot zoneIndex (Some updatedMonster)

        withUpdatedZones state { zones with MonsterZones = updatedMonsterZones } player

let removeModificationsFromSourceInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (sourceCard: CardId)
    : DuelState =
    match zoneSlot zoneIndex (playerZones state player).MonsterZones with
    | None -> failwith $"Expected a monster in zone {zoneIndex}"
    | Some monster ->
        let zones = (playerZones state player)

        let updatedMonster: FieldMonster = {
            monster with
                Modifications =
                    monster.Modifications
                    |> List.filter (function
                        | AttackIncrease (_, source)
                        | AttackDecrease (_, source)
                        | DefenseIncrease (_, source)
                        | DefenseDecrease (_, source)
                        | SwapAttackAndDefense source
                        | OriginalAttackDefense (_, _, source) -> source <> sourceCard)
        }

        let updatedMonsterZones =
            zones.MonsterZones
            |> withZoneSlot zoneIndex (Some updatedMonster)

        withUpdatedZones state { zones with MonsterZones = updatedMonsterZones } player

let remapMonsterTestSourceTo (state: DuelState) (monsterCardId: CardId) (newSource: CardId) : DuelState =
    match BoardQueries.findFieldMonsterByCardId state.Board monsterCardId with
    | None -> state
    | Some (player, zoneIndex, monster) ->
        let zones = (playerZones state player)

        let updatedMonster: FieldMonster = {
            monster with
                Modifications =
                    monster.Modifications |> List.map (remapModificationSource newSource)
        }

        let updatedMonsterZones =
            zones.MonsterZones
            |> withZoneSlot zoneIndex (Some updatedMonster)

        withUpdatedZones state { zones with MonsterZones = updatedMonsterZones } player

let placeFaceUpEquipInFieldZoneEquippedTo
    (state: DuelState)
    (player: PlayerId)
    (equipName: string)
    (monsterName: string)
    : DuelState =
    let card = equipCard equipName
    let monsterCardId = lookupCardId monsterName

    let fieldSpellTrap: FieldSpellTrap = {
        Card = card.Data
        Position = FaceUp
        SetOnTurn = None
        EquippedTo = Some monsterCardId
        ActivatedOnTurn = None
    }

    let zones = (playerZones state player)

    let stateWithEquip =
        withUpdatedZones state { zones with FieldZone = Some fieldSpellTrap } player

    remapMonsterTestSourceTo stateWithEquip monsterCardId card.Data.id

let namedEquipStub (name: string) : Card =
    match findSpellCatalogKey name with
    | Some key -> catalogCard key name
    | None ->
        let card = Equip.create name |> Equip.build
        registerCard name card.Data.id
        rememberCard card
        card

let placeFaceUpSpellTrapEquippedTo
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (equipName: string)
    (monsterName: string)
    (activatedOnTurn: int option)
    : DuelState =
    let card = namedEquipStub equipName
    let monsterCardId = lookupCardId monsterName

    let fieldSpellTrap: FieldSpellTrap = {
        Card = card.Data
        Position = FaceUp
        SetOnTurn = None
        EquippedTo = Some monsterCardId
        ActivatedOnTurn = activatedOnTurn
    }

    let zones = (playerZones state player)

    let updatedSpellTrapZones =
        zones.SpellTrapZones
        |> withZoneSlot zoneIndex (Some fieldSpellTrap)

    withUpdatedZones state { zones with SpellTrapZones = updatedSpellTrapZones } player

let cocoonHasEquipTurnsSinceActivatedAtLeast (minimum: int) : Filter =
    hasEquip (
        Equip.allOf [
            equipHasName "Cocoon of Evolution"
            turnsSinceActivatedAtLeast minimum
        ])

let hasEquipNamedAnyOf (firstName: string) (secondName: string) : Filter =
    hasEquip (Equip.anyOf [ equipHasName firstName; equipHasName secondName ])

let monsterMatchedByFilter (state: DuelState) (monsterName: string) (filter: Filter) : bool =
    let cardId = lookupCardId monsterName

    filter state.Board
    |> List.exists (fun fieldMonster -> fieldMonster.Card.id = cardId)

let hasNoSummonOrSetStartersForCard (state: DuelState) (card: Card) =
    Duel.actions state
    |> List.forall (function
        | NormalSummon id | Action.Set id -> id <> card.Data.id
        | _ -> true)

let hasFlipMonsterAction (state: DuelState) (zoneIndex: int) =
    match cardIdFromActivePlayerMonsterZone state zoneIndex with
    | Some cardId -> Duel.actions state |> List.contains (FlipSummon cardId)
    | None -> false

let hasChangePositionAction (state: DuelState) (zoneIndex: int) =
    match cardIdFromActivePlayerMonsterZone state zoneIndex with
    | Some cardId -> Duel.actions state |> List.contains (ChangePosition cardId)
    | None -> false

let hasDirectAttackAction (state: DuelState) =
    Duel.actions state
    |> List.exists (function
        | Attack (_, Direct) -> true
        | _ -> false)

let hasAttackTargetingOpponentMonster (state: DuelState) (defenderName: string) =
    let defenderCardId = lookupCardId defenderName

    Duel.actions state
    |> List.exists (function
        | Attack (_, AttackTarget.Monster cardId) -> cardId = defenderCardId
        | _ -> false)

let hasSummonOrSetActions (state: DuelState) =
    Duel.actions state
    |> List.exists (function
        | NormalSummon _ | Action.Set _ -> true
        | _ -> false)

let addSpellToHand (state: DuelState) (player: PlayerId) (card: Card) : DuelState =
    rememberCard card
    let zones = (playerZones state player)

    withUpdatedZones state { zones with Hand = card.Data :: zones.Hand } player

let addBlueMedicineToHand (state: DuelState) (player: PlayerId) (name: string) : DuelState =
    addSpellToHand state player (blueMedicineCard name)

let addForestToHand (state: DuelState) (player: PlayerId) (name: string) : DuelState =
    addSpellToHand state player (forestCard name)

let addFieldSpellToHand (state: DuelState) (player: PlayerId) (name: string) : DuelState =
    addSpellToHand state player (fieldSpellCard name)

let addBeastMonsterToHand (state: DuelState) (player: PlayerId) (name: string) (attack: int) (defense: int) : DuelState =
    let card = monsterCardWithType name attack defense 1 Beast
    let zones = (playerZones state player)

    withUpdatedZones state { zones with Hand = card.Data :: zones.Hand } player

let addTypedMonsterToHand
    (state: DuelState)
    (player: PlayerId)
    (name: string)
    (attack: int)
    (defense: int)
    (level: int)
    (monsterType: MonsterType)
  : DuelState =
    let card = monsterCardWithType name attack defense level monsterType
    let zones = (playerZones state player)

    withUpdatedZones state { zones with Hand = card.Data :: zones.Hand } player

let addWindInsectMonsterToHand (state: DuelState) (player: PlayerId) (name: string) (attack: int) (defense: int) : DuelState =
    let card = monsterCardWithTypeAndAttribute name attack defense 4 Insect Wind
    let zones = (playerZones state player)

    withUpdatedZones state { zones with Hand = card.Data :: zones.Hand } player

let addEarthMonsterToHand (state: DuelState) (player: PlayerId) (name: string) (attack: int) (defense: int) (level: int) : DuelState =
    let card = monsterCardWithTypeAndAttribute name attack defense level Beast Earth
    let zones = (playerZones state player)

    withUpdatedZones state { zones with Hand = card.Data :: zones.Hand } player

let addBladeflyToHand (state: DuelState) (player: PlayerId) (name: string) : DuelState =
    let card = bladeflyCard name
    let zones = (playerZones state player)

    withUpdatedZones state { zones with Hand = card.Data :: zones.Hand } player

let addCocoonOfEvolutionToHand (state: DuelState) (player: PlayerId) (name: string) : DuelState =
    let card = cocoonOfEvolutionCard name
    let zones = (playerZones state player)

    withUpdatedZones state { zones with Hand = card.Data :: zones.Hand } player

let private findMonsterCatalogKey (name: string) : string option =
    Cards.all
    |> List.tryPick (function
        | CardDefinition.Monster monster when monster.Key = name || monster.Name = name -> Some monster.Key
        | _ -> None)

let addCatalogMonsterToHand (state: DuelState) (player: PlayerId) (name: string) : DuelState =
    match findMonsterCatalogKey name with
    | None -> failwith $"Unknown catalog monster: {name}"
    | Some key ->
        let card = catalogCard key name
        let zones = (playerZones state player)

        withUpdatedZones state { zones with Hand = card.Data :: zones.Hand } player

let placeTypedMonsterInZoneWithStatsAndAttribute
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (atk: int)
    (def: int)
    (level: int)
    (monsterType: MonsterType)
    (attribute: Attribute)
    (summonedOnTurn: int)
    : DuelState =
    let card = monsterCardWithTypeAndAttribute name atk def level monsterType attribute
    registerCard name card.Data.id

    let fieldMonster: FieldMonster = {
        Card = card.Data
        Position = position
        SummonedOnTurn = summonedOnTurn
        PositionChangedOnTurn = None
        AttackedOnTurn = None
        Modifications = []
    }

    let zones = (playerZones state player)

    let updatedMonsterZones =
        zones.MonsterZones
        |> withZoneSlot zoneIndex (Some fieldMonster)

    withUpdatedZones state { zones with MonsterZones = updatedMonsterZones } player

let placeWindInsectMonsterInZoneWithStats
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (atk: int)
    (def: int)
    (summonedOnTurn: int)
    : DuelState =
    placeTypedMonsterInZoneWithStatsAndAttribute state player zoneIndex position name atk def 4 Insect Wind summonedOnTurn

let placeEarthMonsterInZoneWithStats
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (atk: int)
    (def: int)
    (level: int)
    (summonedOnTurn: int)
    : DuelState =
    placeTypedMonsterInZoneWithStatsAndAttribute state player zoneIndex position name atk def level Beast Earth summonedOnTurn

let placeBladeflyMonsterInZoneWithStats
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (summonedOnTurn: int)
    : DuelState =
    let card = bladeflyCard name

    let fieldMonster: FieldMonster = {
        Card = card.Data
        Position = position
        SummonedOnTurn = summonedOnTurn
        PositionChangedOnTurn = None
        AttackedOnTurn = None
        Modifications = []
    }

    let zones = (playerZones state player)

    let updatedMonsterZones =
        zones.MonsterZones
        |> withZoneSlot zoneIndex (Some fieldMonster)

    withUpdatedZones state { zones with MonsterZones = updatedMonsterZones } player

let spellTrapZoneAt (state: DuelState) (player: PlayerId) (zoneIndex: int) : Board.FieldSpellTrap option =
    zoneSlot zoneIndex (playerZones state player).SpellTrapZones

let fieldZoneAt (state: DuelState) (player: PlayerId) : Board.FieldSpellTrap option =
    (playerZones state player).FieldZone

let placeSpellTrapInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (name: string)
    (position: SpellTrapPosition)
    : DuelState =
    let card = normalSpellCard name

    let fieldSpellTrap: FieldSpellTrap = {
        Card = card.Data
        Position = position
        SetOnTurn = Some (Positive.value state.Board.TurnNumber)
        EquippedTo = None
        ActivatedOnTurn = None
    }

    let zones = (playerZones state player)

    let updatedSpellTrapZones =
        zones.SpellTrapZones
        |> withZoneSlot zoneIndex (Some fieldSpellTrap)

    withUpdatedZones state { zones with SpellTrapZones = updatedSpellTrapZones } player

let placeFaceDownTrapInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (name: string)
    (setOnTurn: int)
    : DuelState =
    let card = trapCardForHand name
    rememberCard card
    registerCard name card.Data.id

    let fieldSpellTrap: FieldSpellTrap = {
        Card = card.Data
        Position = FaceDown
        SetOnTurn = Some setOnTurn
        EquippedTo = None
        ActivatedOnTurn = None
    }

    let zones = (playerZones state player)

    let updatedSpellTrapZones =
        zones.SpellTrapZones
        |> withZoneSlot zoneIndex (Some fieldSpellTrap)

    withUpdatedZones state { zones with SpellTrapZones = updatedSpellTrapZones } player

let placeFaceUpTrapSetOnTurnInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (name: string)
    (setOnTurn: int option)
    : DuelState =
    let card = trapCardForHand name

    let fieldSpellTrap: FieldSpellTrap = {
        Card = card.Data
        Position = FaceUp
        SetOnTurn = setOnTurn
        EquippedTo = None
        ActivatedOnTurn = Some (Positive.value state.Board.TurnNumber)
    }

    let zones = (playerZones state player)

    let updatedSpellTrapZones =
        zones.SpellTrapZones
        |> withZoneSlot zoneIndex (Some fieldSpellTrap)

    withUpdatedZones state { zones with SpellTrapZones = updatedSpellTrapZones } player

let placeFaceUpTrapInZone (state: DuelState) (player: PlayerId) (zoneIndex: int) (name: string) : DuelState =
    placeFaceUpTrapSetOnTurnInZone state player zoneIndex name None

let placeFaceDownCardInSpellTrapZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (setOnTurn: int)
    (card: Card)
    : DuelState =
    let fieldSpellTrap: FieldSpellTrap = {
        Card = card.Data
        Position = FaceDown
        SetOnTurn = Some setOnTurn
        EquippedTo = None
        ActivatedOnTurn = None
    }

    let zones = (playerZones state player)

    let updatedSpellTrapZones =
        zones.SpellTrapZones
        |> withZoneSlot zoneIndex (Some fieldSpellTrap)

    withUpdatedZones state { zones with SpellTrapZones = updatedSpellTrapZones } player

let placeFaceDownTestTrapInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (trapName: string)
    (targetMonsterName: string)
    (setOnTurn: int)
    : DuelState =
    let card =
        match trapName with
        | "Test Destroy" -> testDestroyTrapCard trapName targetMonsterName
        | "Test Reveal" -> testRevealTrapCard trapName targetMonsterName
        | _ -> failwith $"Unknown test trap: {trapName}"

    placeFaceDownCardInSpellTrapZone state player zoneIndex setOnTurn card

let placeCardInFieldZone
    (state: DuelState)
    (player: PlayerId)
    (position: SpellTrapPosition)
    (card: Card)
    : DuelState =
    let fieldSpellTrap: FieldSpellTrap = {
        Card = card.Data
        Position = position
        SetOnTurn = Some (Positive.value state.Board.TurnNumber)
        EquippedTo = None
        ActivatedOnTurn = None
    }

    let zones = (playerZones state player)

    withUpdatedZones state { zones with FieldZone = Some fieldSpellTrap } player

let placeFieldSpell
    (state: DuelState)
    (player: PlayerId)
    (name: string)
    (position: SpellTrapPosition)
    : DuelState =
    placeCardInFieldZone state player position (fieldSpellCard name)

let occupySpellTrapZones (state: DuelState) (player: PlayerId) (zoneIndices: int list) : DuelState =
    zoneIndices
    |> List.fold (fun current zoneIndex ->
        placeSpellTrapInZone current player zoneIndex $"Occupied{zoneIndex}" FaceDown) state

let hasSetSpellTrapAction (state: DuelState) (cardId: CardId) =
    Duel.actions state |> List.contains (Action.Set cardId)

let hasActivateAction (state: DuelState) (cardId: CardId) =
    Duel.actions state |> List.contains (Activate cardId)

let hasSpecialSummonAction (state: DuelState) (cardId: CardId) =
    Duel.actions state |> List.contains (SpecialSummon cardId)

let hasSelectSpellTrapZoneChoice (state: DuelState) (zoneIndex: int) =
    Duel.actions state |> List.contains (SelectTarget (Target.SpellTrapZone zoneIndex))

let pendingResolutionHasChoices (state: DuelState) =
    state.PendingResolution.IsSome

/// <summary>Apply Pass until Pass is no longer among actions (leaves CardInput targeting alone).</summary>
let passThroughFastActionWindows (state: DuelState) : DuelState =
    let rec loop (current: DuelState) =
        match current.PendingResolution with
        | Some (CardInput _) -> current
        | _ when List.contains Pass (Duel.actions current) ->
            match Duel.apply current Pass with
            | Ok next -> loop next
            | Error e -> failwith $"Expected Ok from Pass during fast-action window, got Error {e}"
        | _ -> current

    loop state

let spellTrapZonePosition (state: DuelState) (player: PlayerId) (zoneIndex: int) : SpellTrapPosition option =
    spellTrapZoneAt state player zoneIndex |> Option.map (fun spellTrap -> spellTrap.Position)

let findFieldSpellTrapByCardId (state: DuelState) (cardId: CardId) : Board.FieldSpellTrap option =
    state.Board.Zones
    |> PlayerPair.toList
    |> List.tryPick (fun (_, zones) ->
        zones.SpellTrapZones
        |> ZoneRow.tryFind (fun spellTrap -> spellTrap.Card.id = cardId)
        |> Option.orElse (
            match zones.FieldZone with
            | Some fieldSpell when fieldSpell.Card.id = cardId -> Some fieldSpell
            | _ -> None
        ))

let activatedOnTurnOf (state: DuelState) (cardName: string) : int option =
    let cardId = lookupCardId cardName

    match findFieldSpellTrapByCardId state cardId with
    | Some spellTrap -> spellTrap.ActivatedOnTurn
    | None -> failwith $"Expected field spell/trap named {cardName}"

let setOnTurnOf (state: DuelState) (cardName: string) : int option =
    let cardId = lookupCardId cardName

    match findFieldSpellTrapByCardId state cardId with
    | Some spellTrap -> spellTrap.SetOnTurn
    | None -> failwith $"Expected field spell/trap named {cardName}"

let fieldZonePosition (state: DuelState) (player: PlayerId) : SpellTrapPosition option =
    fieldZoneAt state player |> Option.map (fun fieldSpell -> fieldSpell.Position)

let cardOnField (state: DuelState) (cardName: string) : Card =
    let cardId = lookupCardId cardName

    match BoardQueries.findCardLocation state.Board cardId with
    | Some (BoardQueries.OnField (player, FieldZone.MonsterZone zoneIndex)) ->
        match zoneSlot zoneIndex (playerZones state player).MonsterZones with
        | Some fieldMonster -> DuelStateAccess.requireCard state fieldMonster.Card
        | None -> failwith $"Expected card {cardName} in monster zone {zoneIndex}"
    | Some (BoardQueries.OnField (player, FieldZone.SpellTrapZone zoneIndex)) ->
        match zoneSlot zoneIndex (playerZones state player).SpellTrapZones with
        | Some spellTrap -> DuelStateAccess.requireCard state spellTrap.Card
        | None -> failwith $"Expected card {cardName} in spell trap zone {zoneIndex}"
    | Some (BoardQueries.OnField (player, FieldSpellZone)) ->
        match (playerZones state player).FieldZone with
        | Some fieldSpell -> DuelStateAccess.requireCard state fieldSpell.Card
        | None -> failwith $"Expected card {cardName} in field zone"
    | location -> failwith $"Expected card {cardName} on field, got {location}"

let findCardByName (state: DuelState) (cardName: string) : Card =
    let cardId = lookupCardId cardName

    match BoardQueries.findCardLocation state.Board cardId with
    | Some (BoardQueries.InHand player) ->
        (playerZones state player).Hand
        |> List.find (fun data -> data.id = cardId)
        |> fun data -> DuelStateAccess.requireCard state data
    | Some (BoardQueries.OnField _) -> cardOnField state cardName
    | location -> failwith $"Cannot find card {cardName} in hand or on field, got {location}"

let addNonMonsterToHand (state: DuelState) (player: PlayerId) (name: string) : DuelState =
    let card = blueMedicineCard name
    let zones = (playerZones state player)

    withUpdatedZones state { zones with Hand = card.Data :: zones.Hand } player

let setActivePlayerHandMonsters (state: DuelState) (names: string list) : DuelState =
    let player = Duel.answeringPlayer state
    let zones = (playerZones state player)
    let cards =
        names
        |> List.map (fun name -> vanillaMonster name 100 100 1 Warrior Earth)

    withUpdatedZones state { zones with Hand = CardDataProjection.ofCardList cards } player

let countNormalSummonActions (state: DuelState) =
    Duel.actions state |> List.filter (function NormalSummon _ -> true | _ -> false) |> List.length

let countSetMonsterActions (state: DuelState) =
    let player = Duel.answeringPlayer state
    let hand = (playerZones state player).Hand

    Duel.actions state
    |> List.filter (function
        | Action.Set cardId ->
            hand
            |> List.tryFind (fun card -> card.id = cardId)
            |> Option.exists (fun card ->
                match card.info with
                | CardInfo.Monster _ -> true
                | CardInfo.Spell _ | CardInfo.Trap _ -> false)
        | _ -> false)
    |> List.length

let allAvailableActionsSucceed (state: DuelState) =
    Duel.actions state
    |> List.forall (fun action ->
        match Duel.apply state action with
        | Ok _ -> true
        | Error _ -> false)

let mutable deckEntryList: CardDefinition list = []
let mutable randomDeckForTests: Card list = []

let cardDataName (data: CardData) =
    match data.info with
    | CardInfo.Monster (name, _, _, _, _, _) -> name
    | CardInfo.Spell (name, _) | CardInfo.Trap (name, _) -> name

let cardName (card: Card) =
    cardDataName card.Data

let parseQuotedCardNames (spec: string) : string list =
    if System.String.IsNullOrWhiteSpace spec then
        []
    else
        spec.Split(',')
        |> Array.map (fun part -> part.Trim().Trim('"'))
        |> Array.filter (fun part -> part.Length > 0)
        |> Array.toList

let buildOrderedDeck (names: string list) : Card list =
    names
    |> List.map (fun name -> vanillaMonster name 100 100 1 Warrior Earth)

let bigEyeDefinition () : CardDefinition =
    catalogDefinition "BigEye"

let bigEyeCard () : Card =
    let definition = bigEyeDefinition ()
    let card = Cards.instantiate definition
    registerCard (CardDefinition.name definition) card.Data.id
    rememberCard card
    card

let private placeBigEyeMonsterInZoneWithCard
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (summonedOnTurn: int)
    (card: Card)
    : DuelState =

    let fieldMonster: FieldMonster = {
        Card = card.Data
        Position = FaceDownDefense
        SummonedOnTurn = summonedOnTurn
        PositionChangedOnTurn = None
        AttackedOnTurn = None
        Modifications = []
    }

    let zones = (playerZones state player)

    let updatedMonsterZones =
        zones.MonsterZones
        |> withZoneSlot zoneIndex (Some fieldMonster)

    withUpdatedZones state { zones with MonsterZones = updatedMonsterZones } player

let placeBigEyeMonsterInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (summonedOnTurn: int)
    : DuelState =
    placeBigEyeMonsterInZoneWithCard state player zoneIndex summonedOnTurn (bigEyeCard ())

let placeBigEyeMonsterWithStats
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (attack: int)
    (defense: int)
    (summonedOnTurn: int)
    : DuelState =
    let definition = bigEyeDefinition ()

    match definition with
    | CardDefinition.Monster monster ->
        if monster.Attack <> attack || monster.Defense <> defense then
            failwith
                $"Big Eye catalog stats are {monster.Attack}/{monster.Defense}, got {attack}/{defense}"
    | CardDefinition.Spell _ | CardDefinition.Trap _ -> failwith "Expected Big Eye monster definition"

    placeBigEyeMonsterInZone state player zoneIndex summonedOnTurn

let placeBigEyeMonster (state: DuelState) (player: PlayerId) (zoneIndex: int) (summonedOnTurn: int) : DuelState =
    placeBigEyeMonsterInZone state player zoneIndex summonedOnTurn

let crassClownCard () : Card =
    catalogCard "CrassClown" "Crass Clown"

let dreamClownCard () : Card =
    catalogCard "DreamClown" "Dream Clown"

let validateCatalogMonsterStats (key: string) (attack: int) (defense: int) =
    match catalogDefinition key with
    | CardDefinition.Monster monster when monster.Attack = attack && monster.Defense = defense -> ()
    | CardDefinition.Monster monster ->
        failwith $"Catalog stats for {key} are {monster.Attack}/{monster.Defense}, got {attack}/{defense}"
    | _ -> failwith $"Expected monster catalog definition for {key}"

let private placeCatalogMonsterInZoneWithCard
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (summonedOnTurn: int)
    (card: Card)
    : DuelState =
    rememberCard card

    let fieldMonster: FieldMonster = {
        Card = card.Data
        Position = position
        SummonedOnTurn = summonedOnTurn
        PositionChangedOnTurn = None
        AttackedOnTurn = None
        Modifications = []
    }

    let zones = (playerZones state player)

    let updatedMonsterZones =
        zones.MonsterZones
        |> withZoneSlot zoneIndex (Some fieldMonster)

    withUpdatedZones state { zones with MonsterZones = updatedMonsterZones } player

let placeCrassClownInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (summonedOnTurn: int)
    : DuelState =
    placeCatalogMonsterInZoneWithCard state player zoneIndex position summonedOnTurn (crassClownCard ())

let placeDreamClownInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (summonedOnTurn: int)
    : DuelState =
    placeCatalogMonsterInZoneWithCard state player zoneIndex position summonedOnTurn (dreamClownCard ())

let manEaterBugCard () : Card =
    catalogCard "ManEaterBug" "Man-Eater Bug"

let placeManEaterBugInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (summonedOnTurn: int)
    : DuelState =
    placeCatalogMonsterInZoneWithCard state player zoneIndex position summonedOnTurn (manEaterBugCard ())

let reaperOfTheCardsCard () : Card =
    catalogCard "ReaperOfTheCards" "Reaper of the Cards"

let placeReaperOfTheCardsInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (summonedOnTurn: int)
    : DuelState =
    placeCatalogMonsterInZoneWithCard state player zoneIndex position summonedOnTurn (reaperOfTheCardsCard ())

let skelengelCard () : Card =
    catalogCard "Skelengel" "Skelengel"

let placeSkelengelInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (summonedOnTurn: int)
    : DuelState =
    placeCatalogMonsterInZoneWithCard state player zoneIndex position summonedOnTurn (skelengelCard ())

let theWickedWormBeastCard () : Card =
    catalogCard "TheWickedWormBeast" "The Wicked Worm Beast"

let placeTheWickedWormBeastInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (summonedOnTurn: int)
    : DuelState =
    placeCatalogMonsterInZoneWithCard state player zoneIndex position summonedOnTurn (theWickedWormBeastCard ())

let placeBuffFlipLookReorderMonsterInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (summonedOnTurn: int)
    : DuelState =
    placeCatalogMonsterInZoneWithCard state player zoneIndex position summonedOnTurn (buffFlipLookReorderCard name)

let placeSelfReturnerInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (summonedOnTurn: int)
    : DuelState =
    placeCatalogMonsterInZoneWithCard state player zoneIndex position summonedOnTurn (selfReturnerCard name)

let placeTestIllegalTurnEndedMonsterInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (summonedOnTurn: int)
    : DuelState =
    placeCatalogMonsterInZoneWithCard
        state
        player
        zoneIndex
        position
        summonedOnTurn
        (testIllegalTurnEndedMonster name)

let placeTestMonsterInZone
    (state: DuelState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (card: Card)
    : DuelState =
    placeCatalogMonsterInZoneWithCard state player zoneIndex position (Positive.value state.Board.TurnNumber - 1) card

let playerHasCardInHand (state: DuelState) (player: PlayerId) (cardName: string) : bool =
    let cardId = lookupCardId cardName

    (playerZones state player).Hand
    |> List.exists (fun card -> card.id = cardId)

let setPlayerDeck (state: DuelState) (player: PlayerId) (deck: Card list) : DuelState =
    rememberCards deck
    let zones = (playerZones state player)

    withUpdatedZones state { zones with Deck = CardDataProjection.ofCardList deck } player

/// Reorders the cards the player could draw: the looked-at cards plus the deck beneath them.
/// Card identities are preserved. The looked-at cards keep their count and stay on top in the
/// given order; the deck below takes the rest of the order. Models the deck being settled
/// differently while the player still has looked-at cards to place.
let withLookedCardsAndDeckReordered
    (state: DuelState)
    (player: PlayerId)
    (orderedNames: string list)
    : DuelState =
    let zones = (playerZones state player)

    let ownPrivate =
        state.Board.AdditionalVisibility
        |> List.filter (fun entry ->
            match entry.scope with
            | Private owner -> owner = player
            | Public -> false)

    let otherVisibility =
        state.Board.AdditionalVisibility
        |> List.filter (fun entry ->
            match entry.scope with
            | Private owner -> owner <> player
            | Public -> true)

    let hidden = zones.Deck @ (ownPrivate |> List.map (fun entry -> entry.card))

    let byName = hidden |> List.countBy cardDataName |> Map.ofList
    let requested = orderedNames |> List.countBy id |> Map.ofList

    if byName <> requested then
        let describe (counts: Map<string, int>) =
            counts |> Map.toList |> List.map (fun (name, count) -> $"{name}x{count}") |> String.concat ", "

        failwith
            $"The new order for {player} must use exactly the cards they could draw. Current: [{describe byName}] requested: [{describe requested}]"

    let pools = System.Collections.Generic.Dictionary<string, CardData list>()

    for card in hidden do
        let key = cardDataName card
        let existing = match pools.TryGetValue key with | true, items -> items | _ -> []
        pools.[key] <- existing @ [ card ]

    let ordered =
        orderedNames
        |> List.map (fun name ->
            match pools.[name] with
            | card :: rest ->
                pools.[name] <- rest
                card
            | [] -> failwith $"The new order asks for \"{name}\" more times than the player has it.")

    let lookCount = ownPrivate.Length
    let looked, restDeck = List.splitAt lookCount ordered

    let visibility =
        otherVisibility @ (looked |> List.map (fun card -> { card = card; scope = Private player }))

    let updatedBoard = setPlayerZones state player { zones with Deck = restDeck }
    { state with Board = { updatedBoard with AdditionalVisibility = visibility } }

let deckTopNames (state: DuelState) (player: PlayerId) : string list =
    (playerZones state player).Deck |> List.map cardDataName

let battleResolvingCardId (state: DuelState) : CardId option =
    match state.Board.Phase with
    | BattlePhase (BattleStep.Damage (_, DamageTiming.AfterDamageCalculation (Some cardId, _))) -> Some cardId
    | _ -> None

let currentResolvingCardId (state: DuelState) : CardId option =
    match state.PendingResolution with
    | Some (CardInput (sourceCardId, _, _)) -> Some sourceCardId
    | Some (FastActionWindow _)
    | None -> battleResolvingCardId state

let buildMainPhaseGame
    (activePlayer: PlayerId)
    (turnNumber: int)
    (player1Deck: Card list)
    (player2Deck: Card list)
    : DuelState =
    buildMainPhase1State activePlayer turnNumber player1Deck [] player2Deck []

let decksForPlayer (player: PlayerId) (deck: Card list) : Card list * Card list =
    let empty = buildOrderedDeck []

    match player with
    | Player1 -> (deck, empty)
    | Player2 -> (empty, deck)

let onlySelectTargetCardActions (state: DuelState) =
    Duel.actions state
    |> List.forall (function
        | SelectTarget (Target.Card _) -> true
        | _ -> false)

let hasSelectTargetCardAction (state: DuelState) (cardName: string) =
    let cardId = lookupCardId cardName

    Duel.actions state |> List.contains (SelectTarget (Target.Card cardId))

let testRng = System.Random(0)

let buildDeckFeaturing (featuredKey: string) : Card list * Card =
    let featuredDefinition = catalogDefinition featuredKey

    let fillPool =
        Cards.all
        |> List.filter (fun definition -> CardDefinition.key definition <> featuredKey)

    let entries =
        featuredDefinition ::
        List.init 39 (fun index -> fillPool.[index % fillPool.Length])

    match Cards.build entries with
    | Ok deck ->
        let featuredName = CardDefinition.name featuredDefinition

        let featuredCard =
            deck
            |> List.find (fun card ->
                match card.Data.info with
                | CardInfo.Monster (name, _, _, _, _, _) -> name = featuredName
                | CardInfo.Spell (name, _) | CardInfo.Trap (name, _) -> name = featuredName)

        rememberCards deck

        (deck, featuredCard)
    | Error error -> failwith $"buildDeckFeaturing failed: {error}"

let orderedCatalogDeck () : Card list =
    let entries =
        Cards.all
        |> List.collect (fun definition -> List.init 3 (fun _ -> definition))
        |> List.take 40

    match Cards.build entries with
    | Ok deck -> deck
    | Error error -> failwith $"orderedCatalogDeck failed: {error}"

let buildSeededRandomDecks (seed: int) : System.Random * Card list * Card list =
    let rng = System.Random seed

    let deck1 =
        match Cards.buildRandom rng Cards.all with
        | Ok deck -> deck
        | Error error -> failwith $"buildRandom failed for player 1 deck: {error}"

    let deck2 =
        match Cards.buildRandom rng Cards.all with
        | Ok deck -> deck
        | Error error -> failwith $"buildRandom failed for player 2 deck: {error}"

    (rng, deck1, deck2)

let randomFirstPlayer (rng: System.Random) : PlayerId =
    if rng.Next 2 = 0 then Player1 else Player2

let resolveRandomPlayers (rng: System.Random) : PlayerId -> Player =
    fun _ -> RandomPlayer.create rng

let buildGameOverState (winner: PlayerId) : DuelState =
    let loser = opponentOf winner
    let zones = buildZones loser [] (makeDeck "Hand" 5)

    let board =
        Board.create
            loser
            (positive 2)
            MainPhase1
            zones
            defaultLifePoints

    let board =
        { board with GameOver = Some (winner, DeckOut loser) }

    let initial = DuelStateAccess.createInitial board Map.empty loser []
    rebindFixtureState initial zones

let private positiveCount (count: int) : Positive<int> =
    match Positive.tryCreate count with
    | Ok positive -> positive
    | Error error -> failwith $"Search budget must be positive: {error}"

/// A search budget small enough to keep a whole match fast in tests.
let searchConfig (iterations: int) (worlds: int) (seed: int) : YugiohBot.MctsPlayer.SimulationConfig =
    { IterationsPerDecision = positiveCount iterations
      WorldsPerDecision = positiveCount worlds
      Seed = seed }
