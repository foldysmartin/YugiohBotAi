module internal StepHelpers

open YugiohBot.Cards
open YugiohBot.Duel
open YugiohBot.CardEffects
open YugiohBot.GameLoop
open YugiohBot.RandomPlayer

let mutable private cardRegistry: Map<string, CardId> = Map.empty

let resetCardRegistry () =
    cardRegistry <- Map.empty

let registerCard (name: string) (cardId: CardId) =
    cardRegistry <- cardRegistry |> Map.add name cardId

let lookupCardId (name: string) : CardId =
    match cardRegistry |> Map.tryFind name with
    | Some cardId -> cardId
    | None -> failwith $"Unknown card name: {name}"

let opponentOf = function
    | Player1 -> Player2
    | Player2 -> Player1

let parsePlayer (name: string) : PlayerId =
    match name.Trim().ToLowerInvariant() with
    | "1" | "player 1" | "player1" -> Player1
    | "2" | "player 2" | "player2" -> Player2
    | _ -> failwith $"Unknown player: {name}"

let parsePlayerOrRole (name: string) (state: GameState) : PlayerId =
    match name.Trim().ToLowerInvariant() with
    | "active player" -> state.ActivePlayer
    | "opponent" -> opponentOf state.ActivePlayer
    | other -> parsePlayer other

let makeDeck (prefix: string) (count: int) : Card list =
    List.init count (fun i ->
        let name = $"{prefix}{i}"
        let card = monsterCard name 100 100 1
        registerCard name card.id
        card)

let deckCount (state: GameState) (player: PlayerId) : int =
    state.Zones.[player].Deck.Length

let handCount (state: GameState) (player: PlayerId) : int =
    state.Zones.[player].Hand.Length

let buildMonsterZones () = List.init 5 (fun _ -> None)

let defaultLifePoints =
    Map.ofList [ Player1, 8000; Player2, 8000 ]

let buildMainPhase1State
    (activePlayer: PlayerId)
    (turnNumber: int)
    (p1Deck: Card list)
    (p1Hand: Card list)
    (p2Deck: Card list)
    (p2Hand: Card list)
    : GameState =
    let buildPlayerZones deck hand =
        { Deck = deck
          Hand = hand
          MonsterZones = buildMonsterZones ()
          Graveyard = []
          NormalSummonOnTurn = None }

    {
        PlayerTurn = activePlayer
        ActivePlayer = activePlayer
        TurnNumber = turnNumber
        Phase = MainPhase1
        Zones =
            Map.ofList
                [ Player1, buildPlayerZones p1Deck p1Hand
                  Player2, buildPlayerZones p2Deck p2Hand ]
        LifePoints = defaultLifePoints
        GameOver = None
        PendingResolution = None
        AdditionalVisibility = None
    }

let buildZones (activePlayer: PlayerId) (deck: Card list) (hand: Card list) : Map<PlayerId, PlayerZones> =
    let empty =
        { Deck = []
          Hand = []
          MonsterZones = buildMonsterZones ()
          Graveyard = []
          NormalSummonOnTurn = None }

    let active =
        { Deck = deck
          Hand = hand
          MonsterZones = buildMonsterZones ()
          Graveyard = []
          NormalSummonOnTurn = None }

    match activePlayer with
    | Player1 -> Map.ofList [ Player1, active; Player2, empty ]
    | Player2 -> Map.ofList [ Player1, empty; Player2, active ]

let setBattlePhase (turnNumber: int) (state: GameState) : GameState =
    { state with Phase = BattlePhase BattleStep.Battle; TurnNumber = turnNumber }

let findHandCardByName (state: GameState) (player: PlayerId) (name: string) : Card =
    state.Zones.[player].Hand
    |> List.find (fun card ->
        match card.info with
        | CardInfo.Monster (cardName, _, _, _) -> cardName = name
        | Other cardName -> cardName = name)

let addMonsterToHand (state: GameState) (player: PlayerId) (name: string) : GameState =
    let card = monsterCard name 100 100 1
    registerCard name card.id
    let zones = state.Zones.[player]

    { state with
        Zones = state.Zones |> Map.add player { zones with Hand = card :: zones.Hand } }

let placeMonsterInZoneWithStatsAndFlags
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (atk: int)
    (def: int)
    (summonedOnTurn: int)
    (positionChangedOnTurn: int option)
    : GameState =
    let card = monsterCard name atk def 1
    registerCard name card.id

    let fieldMonster = {
        Card = card
        Position = position
        SummonedOnTurn = summonedOnTurn
        PositionChangedOnTurn = positionChangedOnTurn
        AttackedOnTurn = None
    }

    let zones = state.Zones.[player]

    let updatedMonsterZones =
        zones.MonsterZones
        |> List.mapi (fun i existing -> if i = zoneIndex then Some fieldMonster else existing)

    { state with
        Zones =
            state.Zones
            |> Map.add player { zones with MonsterZones = updatedMonsterZones } }

let placeMonsterInZoneWithStats
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (atk: int)
    (def: int)
    (summonedOnTurn: int)
    : GameState =
    placeMonsterInZoneWithStatsAndFlags state player zoneIndex position name atk def summonedOnTurn None

let placeMonsterInZone
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (summonedOnTurn: int)
    : GameState =
    placeMonsterInZoneWithStats state player zoneIndex position name 100 100 summonedOnTurn

let monsterZoneAt (state: GameState) (player: PlayerId) (zoneIndex: int) : FieldMonster option =
    state.Zones.[player].MonsterZones.[zoneIndex]

let setDamagePhase
    (state: GameState)
    (attackerZoneIndex: int)
    (target: AttackTarget)
    (timing: DamageTiming)
    : GameState =
    match monsterZoneAt state state.ActivePlayer attackerZoneIndex with
    | None -> failwith $"No attacker in zone {attackerZoneIndex}"
    | Some attacker ->
        let context = {
            attackerId = attacker.Card.id
            target = target
        }

        { state with Phase = BattlePhase (Damage (context, timing)) }

let placeDeckCardActionCount (state: GameState) =
    actions state
    |> List.filter (function
        | PlaceDeckCard _ -> true
        | _ -> false)
    |> List.length

let placeFaceDownMonster state player zoneIndex name summonedOnTurn =
    placeMonsterInZone state player zoneIndex FaceDownDefense name summonedOnTurn

let placeFaceUpAttack state player zoneIndex name summonedOnTurn =
    placeMonsterInZone state player zoneIndex FaceUpAttack name summonedOnTurn

let monsterZonePosition (state: GameState) (player: PlayerId) (zoneIndex: int) : Position option =
    monsterZoneAt state player zoneIndex |> Option.map (fun m -> m.Position)

let monsterCardWithLevel name attack defense level : Card =
    let card = monsterCard name attack defense level
    registerCard name card.id
    card

let addLevelMonsterToHand (state: GameState) (player: PlayerId) (name: string) (level: int) : GameState =
    let card = monsterCardWithLevel name 100 100 level
    let zones = state.Zones.[player]

    { state with
        Zones = state.Zones |> Map.add player { zones with Hand = card :: zones.Hand } }

let hasNormalSummonStarter (state: GameState) (cardId: CardId) =
    actions state |> List.contains (NormalSummon cardId)

let hasSetMonsterStarter (state: GameState) (cardId: CardId) =
    actions state |> List.contains (SetMonster cardId)

let hasTributeChoice (state: GameState) (cardId: CardId) =
    actions state |> List.contains (Tribute cardId)

let hasSelectZoneChoice (state: GameState) (zoneIndex: int) =
    actions state |> List.contains (SelectZone zoneIndex)

let hasNoSummonOrSetStartersForCard (state: GameState) (card: Card) =
    actions state
    |> List.forall (function
        | NormalSummon id | SetMonster id -> id <> card.id
        | _ -> true)

let hasFlipMonsterAction (state: GameState) (zoneIndex: int) =
    actions state |> List.contains (FlipMonster zoneIndex)

let hasChangePositionAction (state: GameState) (zoneIndex: int) =
    actions state |> List.contains (ChangePosition zoneIndex)

let hasDirectAttackAction (state: GameState) =
    actions state
    |> List.exists (function
        | Attack (_, Direct) -> true
        | _ -> false)

let hasAttackTargetingOpponentMonster (state: GameState) (defenderName: string) =
    let defenderCardId = lookupCardId defenderName

    actions state
    |> List.exists (function
        | Attack (_, AttackTarget.Monster cardId) -> cardId = defenderCardId
        | _ -> false)

let hasSummonOrSetActions (state: GameState) =
    actions state
    |> List.exists (function
        | NormalSummon _ | SetMonster _ -> true
        | _ -> false)

let nonMonsterCard (name: string) : Card =
    let cardId = System.Guid.NewGuid()
    registerCard name cardId

    {
        id = cardId
        info = Other name
        canNormalSummon = fun _ -> false
        canNormalSet = fun _ -> false
        canFlipSummon = fun _ -> false
        canChangePosition = fun _ -> false
        canAttack = fun _ -> false
        normalSummon = fun _ -> Error (NotAMonster cardId)
        normalSet = fun _ -> Error (NotAMonster cardId)
        flipSummon = fun _ -> Error (NotAMonster cardId)
        changePosition = fun _ -> Error (NotAMonster cardId)
        resolveFlip = fun _ -> Ok (ActionResolution.Resolved [])
    }

let addNonMonsterToHand (state: GameState) (player: PlayerId) (name: string) : GameState =
    let card = nonMonsterCard name
    let zones = state.Zones.[player]

    { state with
        Zones = state.Zones |> Map.add player { zones with Hand = card :: zones.Hand } }

let setActivePlayerHandMonsters (state: GameState) (names: string list) : GameState =
    let player = state.ActivePlayer
    let zones = state.Zones.[player]
    let cards =
        names
        |> List.map (fun name ->
            let card = monsterCard name 100 100 1
            registerCard name card.id
            card)

    { state with
        Zones = state.Zones |> Map.add player { zones with Hand = cards } }

let countNormalSummonActions (state: GameState) =
    actions state |> List.filter (function NormalSummon _ -> true | _ -> false) |> List.length

let countSetMonsterActions (state: GameState) =
    actions state |> List.filter (function SetMonster _ -> true | _ -> false) |> List.length

let allAvailableActionsSucceed (state: GameState) =
    actions state
    |> List.forall (fun action ->
        match apply state action with
        | Ok _ -> true
        | Error _ -> false)

let mutable deckEntryList: CardDefinition list = []
let mutable randomDeckForTests: Card list = []

let mutable resolvingCardId: CardId option = None

let clearResolvingCard () =
    resolvingCardId <- None

let cardName (card: Card) =
    match card.info with
    | CardInfo.Monster (name, _, _, _) -> name
    | Other name -> name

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
    |> List.map (fun name ->
        let card = monsterCard name 100 100 1
        registerCard name card.id
        card)

let bigEyeDefinition () : CardDefinition =
    Cards.all |> List.find (fun definition -> definition.Key = "BigEye")

let bigEyeCard () : Card =
    let definition = bigEyeDefinition ()
    let card = Cards.instantiate definition
    registerCard definition.Name card.id
    card

let private placeBigEyeMonsterInZoneWithCard
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (summonedOnTurn: int)
    (card: Card)
    : GameState =

    let fieldMonster = {
        Card = card
        Position = FaceDownDefense
        SummonedOnTurn = summonedOnTurn
        PositionChangedOnTurn = None
        AttackedOnTurn = None
    }

    let zones = state.Zones.[player]

    let updatedMonsterZones =
        zones.MonsterZones
        |> List.mapi (fun index existing -> if index = zoneIndex then Some fieldMonster else existing)

    { state with
        Zones =
            state.Zones
            |> Map.add player { zones with MonsterZones = updatedMonsterZones } }

let placeBigEyeMonsterInZone
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (summonedOnTurn: int)
    : GameState =
    placeBigEyeMonsterInZoneWithCard state player zoneIndex summonedOnTurn (bigEyeCard ())

let placeBigEyeMonsterWithStats
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (attack: int)
    (defense: int)
    (summonedOnTurn: int)
    : GameState =
    let definition = bigEyeDefinition ()

    if definition.Attack <> attack || definition.Defense <> defense then
        failwith
            $"Big Eye catalog stats are {definition.Attack}/{definition.Defense}, got {attack}/{defense}"

    placeBigEyeMonsterInZone state player zoneIndex summonedOnTurn

let placeBigEyeMonster (state: GameState) (player: PlayerId) (zoneIndex: int) (summonedOnTurn: int) : GameState =
    placeBigEyeMonsterInZone state player zoneIndex summonedOnTurn

let setPlayerDeck (state: GameState) (player: PlayerId) (deck: Card list) : GameState =
    let zones = state.Zones.[player]

    { state with
        Zones = state.Zones |> Map.add player { zones with Deck = deck } }

let deckTopNames (state: GameState) (player: PlayerId) : string list =
    state.Zones.[player].Deck |> List.map cardName

let battleResolvingCardId (state: GameState) : CardId option =
    match state.Phase with
    | BattlePhase (BattleStep.Damage (_, DamageTiming.AfterDamageCalculation (Some cardId, _))) -> Some cardId
    | _ -> None

let currentResolvingCardId (state: GameState) : CardId option =
    match battleResolvingCardId state with
    | Some cardId -> Some cardId
    | None -> resolvingCardId

let buildMainPhaseGame
    (activePlayer: PlayerId)
    (turnNumber: int)
    (player1Deck: Card list)
    (player2Deck: Card list)
    : GameState =
    buildMainPhase1State activePlayer turnNumber player1Deck [] player2Deck []

let decksForPlayer (player: PlayerId) (deck: Card list) : Card list * Card list =
    let empty = buildOrderedDeck []

    match player with
    | Player1 -> (deck, empty)
    | Player2 -> (empty, deck)

let onlyPlaceDeckCardActions (state: GameState) =
    actions state
    |> List.forall (function
        | PlaceDeckCard _ -> true
        | _ -> false)

let hasPlaceDeckCardAction (state: GameState) (cardName: string) =
    let cardId = lookupCardId cardName

    actions state |> List.contains (PlaceDeckCard cardId)

let testRng = System.Random(0)

let buildDeckFeaturing (featuredKey: string) : Card list * Card =
    let featuredDefinition =
        Cards.all
        |> List.find (fun definition -> definition.Key = featuredKey)

    let fillPool =
        Cards.all
        |> List.filter (fun definition -> definition.Key <> featuredKey)

    let entries =
        featuredDefinition ::
        List.init 39 (fun index -> fillPool.[index % fillPool.Length])

    match Cards.build entries with
    | Ok deck ->
        let featuredCard =
            deck
            |> List.find (fun card ->
                match card.info with
                | CardInfo.Monster (name, _, _, _) -> name = featuredDefinition.Name
                | _ -> false)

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

let buildGameOverState (winner: PlayerId) : GameState =
    let loser = opponentOf winner

    {
        PlayerTurn = loser
        ActivePlayer = loser
        TurnNumber = 2
        Phase = MainPhase1
        Zones = buildZones loser [] (makeDeck "Hand" 5)
        LifePoints = defaultLifePoints
        GameOver = Some (winner, DeckOut loser)
        PendingResolution = None
        AdditionalVisibility = None
    }
