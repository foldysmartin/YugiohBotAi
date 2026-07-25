module internal StepHelpers

open YugiohBot.Cards
open YugiohBot.Duel
open YugiohBot.CardEffects
open YugiohBot.CardEffects.Filters
open YugiohBot.CardEffects.Monster
open YugiohBot.CardEffects.Targeting
open YugiohBot.CardEffects.Spell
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

let parsePlayerOrRole (name: string) (state: GameState) : PlayerId =
    match name.Trim().ToLowerInvariant() with
    | "active player" -> state.ActivePlayer
    | "opponent" -> opponentOf state.ActivePlayer
    | other -> parsePlayer other

let vanillaMonster name attack defense level monsterType attribute : Card =
    let card = create name level attack defense monsterType attribute |> build
    registerCard name card.id
    card

let makeDeck (prefix: string) (count: int) : Card list =
    List.init count (fun i ->
        let name = $"{prefix}{i}"
        vanillaMonster name 100 100 1 Warrior Earth)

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
          SpellTrapZones = List.init 5 (fun _ -> None)
          FieldZone = None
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
        Chain = Chain.Empty
        AdditionalVisibility = []
    }

let buildZones (activePlayer: PlayerId) (deck: Card list) (hand: Card list) : Map<PlayerId, PlayerZones> =
    let empty =
        { Deck = []
          Hand = []
          MonsterZones = buildMonsterZones ()
          SpellTrapZones = List.init 5 (fun _ -> None)
          FieldZone = None
          Graveyard = []
          NormalSummonOnTurn = None }

    let active =
        { Deck = deck
          Hand = hand
          MonsterZones = buildMonsterZones ()
          SpellTrapZones = List.init 5 (fun _ -> None)
          FieldZone = None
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
        | CardInfo.Monster (cardName, _, _, _, _, _) -> cardName = name
        | CardInfo.Spell (cardName, _) | CardInfo.Trap (cardName, _) -> cardName = name)

let addMonsterToHand (state: GameState) (player: PlayerId) (name: string) : GameState =
    let card = vanillaMonster name 100 100 1 Warrior Earth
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
    let card = vanillaMonster name atk def 1 Warrior Earth
    registerCard name card.id

    let fieldMonster = {
        Card = card
        Position = position
        SummonedOnTurn = summonedOnTurn
        PositionChangedOnTurn = positionChangedOnTurn
        AttackedOnTurn = None
        Modifications = []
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

let placeMonsterWithModifiers
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (atk: int)
    (def: int)
    (attackModifier: int)
    (defenseModifier: int)
    (summonedOnTurn: int)
    : GameState =
    let card = vanillaMonster name atk def 1 Warrior Earth
    registerCard name card.id

    let fieldMonster = {
        Card = card
        Position = position
        SummonedOnTurn = summonedOnTurn
        PositionChangedOnTurn = None
        AttackedOnTurn = None
        Modifications = modificationsFromShorthand attackModifier defenseModifier
    }

    let zones = state.Zones.[player]

    let updatedMonsterZones =
        zones.MonsterZones
        |> List.mapi (fun i existing -> if i = zoneIndex then Some fieldMonster else existing)

    { state with
        Zones =
            state.Zones
            |> Map.add player { zones with MonsterZones = updatedMonsterZones } }

let effectiveMonsterStats (state: GameState) (player: PlayerId) (zoneIndex: int) : int * int =
    match state.Zones.[player].MonsterZones.[zoneIndex] with
    | None -> failwith $"No monster in player {player} zone {zoneIndex}"
    | Some monster -> GameQueries.monsterStats monster

let monsterZoneAt (state: GameState) (player: PlayerId) (zoneIndex: int) : FieldMonster option =
    if zoneIndex < 0 || zoneIndex >= List.length state.Zones.[player].MonsterZones then
        None
    else
        state.Zones.[player].MonsterZones.[zoneIndex]

let cardIdFromActivePlayerMonsterZone (state: GameState) (zoneIndex: int) : CardId option =
    monsterZoneAt state state.ActivePlayer zoneIndex
    |> Option.map (fun fieldMonster -> fieldMonster.Card.id)

let cardIdForMonsterZoneAction (state: GameState) (zoneIndex: int) : CardId =
    match cardIdFromActivePlayerMonsterZone state zoneIndex with
    | Some cardId -> cardId
    | None -> System.Guid.NewGuid()

let flipSummonForZone (state: GameState) (zoneIndex: int) : GameAction =
    FlipSummon (cardIdForMonsterZoneAction state zoneIndex)

let changePositionForZone (state: GameState) (zoneIndex: int) : GameAction =
    ChangePosition (cardIdForMonsterZoneAction state zoneIndex)

let attackFromZone (state: GameState) (zoneIndex: int) (target: AttackTarget) : GameAction =
    Attack (cardIdForMonsterZoneAction state zoneIndex, target)

let endTurn = ChangePhase EndPhase
let enterBattlePhase = ChangePhase (BattlePhase BattleStep.Battle)
let enterMainPhase2 = ChangePhase MainPhase2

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

let selectTargetCardActionCount (state: GameState) =
    Duel.actions state
    |> List.filter (function
        | SelectTarget (Target.Card _) -> true
        | _ -> false)
    |> List.length

let placeFaceDownMonster state player zoneIndex name summonedOnTurn =
    placeMonsterInZone state player zoneIndex FaceDownDefense name summonedOnTurn

let placeFaceUpAttack state player zoneIndex name summonedOnTurn =
    placeMonsterInZone state player zoneIndex FaceUpAttack name summonedOnTurn

let monsterZonePosition (state: GameState) (player: PlayerId) (zoneIndex: int) : Position option =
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
    registerCard displayName card.id

    match card.info with
    | CardInfo.Monster (_, attack, defense, level, monsterType, attribute) ->
        { card with info = CardInfo.Monster (displayName, attack, defense, level, monsterType, attribute) }
    | CardInfo.Spell (_, spellType) ->
        { card with info = CardInfo.Spell (displayName, spellType) }
    | CardInfo.Trap (_, trapType) ->
        { card with info = CardInfo.Trap (displayName, trapType) }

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
/// Test-only Normal Trap: on resolve looks at the controller's deck and pauses for reorder
/// (mirrors Big Eye look-reorder events so mid-chain CardInput can be exercised via the public API).
/// </summary>
let deckPeekTrapCard (name: string) (lookCount: int) : Card =
    let baseCard = Trap.Normal.create name |> Trap.Normal.build
    let cardId = baseCard.id

    let rec buildPlaceDeckContinueWith
        (remainingLooked: Card list)
        (placedSoFar: CardId list)
        : GameAction -> Result<ActionResolution, GameError> =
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

    let awaitReorderFromVisibility (state: GameState) : ActionResolution =
        let looked =
            state.AdditionalVisibility
            |> List.choose (fun entry ->
                match entry.scope with
                | Private player when player = state.ActivePlayer -> Some entry.card
                | Public
                | Private _ -> None)

        if List.isEmpty looked then
            ActionResolution.Resolvable (fun _ -> [])
        else
            ActionResolution.AwaitingInput (
                looked |> List.map (fun card -> SelectTarget (Target.Card card.id)),
                buildPlaceDeckContinueWith looked []
            )

    let card = {
        baseCard with
            triggerEffect =
                fun state event ->
                    match event with
                    | Activated activatedId when activatedId = cardId ->
                        ActionResolution.Resolvable (fun resolveState ->
                            let player = resolveState.ActivePlayer
                            let deck = resolveState.Zones.[player].Deck
                            let count = min lookCount (List.length deck)

                            if count = 0 then
                                [ Destroyed cardId ]
                            else
                                let lookedIds =
                                    deck
                                    |> List.take count
                                    |> List.map (fun looked -> looked.id)

                                [ Destroyed cardId; LookedAtDeck (player, lookedIds, cardId) ])
                    | LookedAtDeck (player, _, sourceCardId) when
                        sourceCardId = cardId
                        && player = state.ActivePlayer
                        && match GameQueries.findCardLocation state cardId with
                           | OnField (owner, _) -> owner = player
                           | InGraveyard owner -> owner = player
                           | _ -> false
                        ->
                        awaitReorderFromVisibility state
                    | _ -> ActionResolution.Resolvable (fun _ -> [])
    }

    registerCard name card.id
    card

/// <summary>Test-only Normal Trap: destroys a named monster (via card registry) then itself.</summary>
let testDestroyTrapCard (name: string) (targetMonsterName: string) : Card =
    let baseCard = Trap.Normal.create name |> Trap.Normal.build
    let cardId = baseCard.id

    let card = {
        baseCard with
            triggerEffect =
                fun _state event ->
                    match event with
                    | Activated activatedId when activatedId = cardId ->
                        ActionResolution.Resolvable (fun _ ->
                            [
                                Destroyed (lookupCardId targetMonsterName)
                                Destroyed cardId
                            ])
                    | _ -> ActionResolution.Resolvable (fun _ -> [])
    }

    registerCard name card.id
    card

/// <summary>Test-only Normal Trap: flips a named face-down monster face-up, then destroys itself.</summary>
let testRevealTrapCard (name: string) (targetMonsterName: string) : Card =
    let baseCard = Trap.Normal.create name |> Trap.Normal.build
    let cardId = baseCard.id

    let card = {
        baseCard with
            triggerEffect =
                fun _state event ->
                    match event with
                    | Activated activatedId when activatedId = cardId ->
                        ActionResolution.Resolvable (fun _ ->
                            [
                                Flipped (lookupCardId targetMonsterName)
                                Destroyed cardId
                            ])
                    | _ -> ActionResolution.Resolvable (fun _ -> [])
    }

    registerCard name card.id
    card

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
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (atk: int)
    (def: int)
    (level: int)
    (monsterType: MonsterType)
    (summonedOnTurn: int)
    : GameState =
    let card = monsterCardWithType name atk def level monsterType
    registerCard name card.id

    let fieldMonster = {
        Card = card
        Position = position
        SummonedOnTurn = summonedOnTurn
        PositionChangedOnTurn = None
        AttackedOnTurn = None
        Modifications = []
    }

    let zones = state.Zones.[player]

    let updatedMonsterZones =
        zones.MonsterZones
        |> List.mapi (fun i existing -> if i = zoneIndex then Some fieldMonster else existing)

    { state with
        Zones =
            state.Zones
            |> Map.add player { zones with MonsterZones = updatedMonsterZones } }

let placeBeastMonsterInZoneWithStats
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (atk: int)
    (def: int)
    (summonedOnTurn: int)
    : GameState =
    placeTypedMonsterInZoneWithStats state player zoneIndex position name atk def 1 Beast summonedOnTurn

let addLevelMonsterToHand (state: GameState) (player: PlayerId) (name: string) (level: int) : GameState =
    let card = monsterCardWithLevel name 100 100 level
    let zones = state.Zones.[player]

    { state with
        Zones = state.Zones |> Map.add player { zones with Hand = card :: zones.Hand } }

let hasNormalSummonStarter (state: GameState) (cardId: CardId) =
    Duel.actions state |> List.contains (NormalSummon cardId)

let hasSetMonsterStarter (state: GameState) (cardId: CardId) =
    Duel.actions state |> List.contains (GameAction.Set cardId)

let hasTributeChoice (state: GameState) (cardId: CardId) =
    Duel.actions state |> List.contains (SelectTarget (Target.Card cardId))

let hasSelectZoneChoice (state: GameState) (zoneIndex: int) =
    Duel.actions state |> List.contains (SelectTarget (Target.MonsterZone zoneIndex))

let hasSelectPlayerChoice (state: GameState) (player: PlayerId) =
    Duel.actions state |> List.contains (SelectTarget (Target.Player player))

let hasSelectEquipTargetChoice (state: GameState) (monsterName: string) =
    let monsterCardId = lookupCardId monsterName
    Duel.actions state |> List.contains (SelectTarget (Card monsterCardId))

let isEquippedTo (state: GameState) (equipName: string) (monsterName: string) =
    let equipCardId = lookupCardId equipName
    let monsterCardId = lookupCardId monsterName

    match GameQueries.equippedTo state equipCardId with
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
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (modifications: Modification list)
    : GameState =
    match state.Zones.[player].MonsterZones.[zoneIndex] with
    | None -> failwith $"Expected a monster in zone {zoneIndex}"
    | Some monster ->
        let zones = state.Zones.[player]

        let updatedMonster = {
            monster with
                Modifications = monster.Modifications @ modifications
        }

        let updatedMonsterZones =
            zones.MonsterZones
            |> List.mapi (fun index existing ->
                if index = zoneIndex then Some updatedMonster else existing)

        { state with
            Zones =
                state.Zones
                |> Map.add player { zones with MonsterZones = updatedMonsterZones } }

let removeModificationsFromSourceInZone
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (sourceCard: CardId)
    : GameState =
    match state.Zones.[player].MonsterZones.[zoneIndex] with
    | None -> failwith $"Expected a monster in zone {zoneIndex}"
    | Some monster ->
        let zones = state.Zones.[player]

        let updatedMonster = {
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
            |> List.mapi (fun index existing ->
                if index = zoneIndex then Some updatedMonster else existing)

        { state with
            Zones =
                state.Zones
                |> Map.add player { zones with MonsterZones = updatedMonsterZones } }

let remapMonsterTestSourceTo (state: GameState) (monsterCardId: CardId) (newSource: CardId) : GameState =
    match GameQueries.findFieldMonsterByCardId state monsterCardId with
    | None -> state
    | Some (player, zoneIndex, monster) ->
        let zones = state.Zones.[player]

        let updatedMonster = {
            monster with
                Modifications =
                    monster.Modifications |> List.map (remapModificationSource newSource)
        }

        let updatedMonsterZones =
            zones.MonsterZones
            |> List.mapi (fun index existing ->
                if index = zoneIndex then Some updatedMonster else existing)

        { state with
            Zones =
                state.Zones
                |> Map.add player { zones with MonsterZones = updatedMonsterZones } }

let placeFaceUpEquipInFieldZoneEquippedTo
    (state: GameState)
    (player: PlayerId)
    (equipName: string)
    (monsterName: string)
    : GameState =
    let card = equipCard equipName
    let monsterCardId = lookupCardId monsterName

    let fieldSpellTrap = {
        Card = card
        Position = FaceUp
        SetOnTurn = None
        EquippedTo = Some monsterCardId
        ActivatedOnTurn = None
    }

    let zones = state.Zones.[player]

    let stateWithEquip = {
        state with
            Zones = state.Zones |> Map.add player { zones with FieldZone = Some fieldSpellTrap }
    }

    remapMonsterTestSourceTo stateWithEquip monsterCardId card.id

let namedEquipStub (name: string) : Card =
    match findSpellCatalogKey name with
    | Some key -> catalogCard key name
    | None ->
        let card = Equip.create name |> Equip.build
        registerCard name card.id
        card

let placeFaceUpSpellTrapEquippedTo
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (equipName: string)
    (monsterName: string)
    (activatedOnTurn: int option)
    : GameState =
    let card = namedEquipStub equipName
    let monsterCardId = lookupCardId monsterName

    let fieldSpellTrap = {
        Card = card
        Position = FaceUp
        SetOnTurn = None
        EquippedTo = Some monsterCardId
        ActivatedOnTurn = activatedOnTurn
    }

    let zones = state.Zones.[player]

    let updatedSpellTrapZones =
        zones.SpellTrapZones
        |> List.mapi (fun index existing -> if index = zoneIndex then Some fieldSpellTrap else existing)

    { state with
        Zones =
            state.Zones
            |> Map.add player { zones with SpellTrapZones = updatedSpellTrapZones } }

let cocoonHasEquipTurnsSinceActivatedAtLeast (minimum: int) : Filter =
    hasEquip (
        Equip.allOf [
            equipHasName "Cocoon of Evolution"
            turnsSinceActivatedAtLeast minimum
        ])

let monsterMatchedByFilter (state: GameState) (monsterName: string) (filter: Filter) : bool =
    let cardId = lookupCardId monsterName

    filter state
    |> List.exists (fun fieldMonster -> fieldMonster.Card.id = cardId)

let hasNoSummonOrSetStartersForCard (state: GameState) (card: Card) =
    Duel.actions state
    |> List.forall (function
        | NormalSummon id | GameAction.Set id -> id <> card.id
        | _ -> true)

let hasFlipMonsterAction (state: GameState) (zoneIndex: int) =
    match cardIdFromActivePlayerMonsterZone state zoneIndex with
    | Some cardId -> Duel.actions state |> List.contains (FlipSummon cardId)
    | None -> false

let hasChangePositionAction (state: GameState) (zoneIndex: int) =
    match cardIdFromActivePlayerMonsterZone state zoneIndex with
    | Some cardId -> Duel.actions state |> List.contains (ChangePosition cardId)
    | None -> false

let hasDirectAttackAction (state: GameState) =
    Duel.actions state
    |> List.exists (function
        | Attack (_, Direct) -> true
        | _ -> false)

let hasAttackTargetingOpponentMonster (state: GameState) (defenderName: string) =
    let defenderCardId = lookupCardId defenderName

    Duel.actions state
    |> List.exists (function
        | Attack (_, AttackTarget.Monster cardId) -> cardId = defenderCardId
        | _ -> false)

let hasSummonOrSetActions (state: GameState) =
    Duel.actions state
    |> List.exists (function
        | NormalSummon _ | GameAction.Set _ -> true
        | _ -> false)

let addSpellToHand (state: GameState) (player: PlayerId) (card: Card) : GameState =
    let zones = state.Zones.[player]

    { state with
        Zones = state.Zones |> Map.add player { zones with Hand = card :: zones.Hand } }

let addBlueMedicineToHand (state: GameState) (player: PlayerId) (name: string) : GameState =
    addSpellToHand state player (blueMedicineCard name)

let addForestToHand (state: GameState) (player: PlayerId) (name: string) : GameState =
    addSpellToHand state player (forestCard name)

let addFieldSpellToHand (state: GameState) (player: PlayerId) (name: string) : GameState =
    addSpellToHand state player (fieldSpellCard name)

let addBeastMonsterToHand (state: GameState) (player: PlayerId) (name: string) (attack: int) (defense: int) : GameState =
    let card = monsterCardWithType name attack defense 1 Beast
    let zones = state.Zones.[player]

    { state with
        Zones = state.Zones |> Map.add player { zones with Hand = card :: zones.Hand } }

let addTypedMonsterToHand
    (state: GameState)
    (player: PlayerId)
    (name: string)
    (attack: int)
    (defense: int)
    (level: int)
    (monsterType: MonsterType)
  : GameState =
    let card = monsterCardWithType name attack defense level monsterType
    let zones = state.Zones.[player]

    { state with
        Zones = state.Zones |> Map.add player { zones with Hand = card :: zones.Hand } }

let addWindInsectMonsterToHand (state: GameState) (player: PlayerId) (name: string) (attack: int) (defense: int) : GameState =
    let card = monsterCardWithTypeAndAttribute name attack defense 4 Insect Wind
    let zones = state.Zones.[player]

    { state with
        Zones = state.Zones |> Map.add player { zones with Hand = card :: zones.Hand } }

let addEarthMonsterToHand (state: GameState) (player: PlayerId) (name: string) (attack: int) (defense: int) (level: int) : GameState =
    let card = monsterCardWithTypeAndAttribute name attack defense level Beast Earth
    let zones = state.Zones.[player]

    { state with
        Zones = state.Zones |> Map.add player { zones with Hand = card :: zones.Hand } }

let addBladeflyToHand (state: GameState) (player: PlayerId) (name: string) : GameState =
    let card = bladeflyCard name
    let zones = state.Zones.[player]

    { state with
        Zones = state.Zones |> Map.add player { zones with Hand = card :: zones.Hand } }

let addCocoonOfEvolutionToHand (state: GameState) (player: PlayerId) (name: string) : GameState =
    let card = cocoonOfEvolutionCard name
    let zones = state.Zones.[player]

    { state with
        Zones = state.Zones |> Map.add player { zones with Hand = card :: zones.Hand } }

let private findMonsterCatalogKey (name: string) : string option =
    Cards.all
    |> List.tryPick (function
        | CardDefinition.Monster monster when monster.Key = name || monster.Name = name -> Some monster.Key
        | _ -> None)

let addCatalogMonsterToHand (state: GameState) (player: PlayerId) (name: string) : GameState =
    match findMonsterCatalogKey name with
    | None -> failwith $"Unknown catalog monster: {name}"
    | Some key ->
        let card = catalogCard key name
        let zones = state.Zones.[player]

        { state with
            Zones = state.Zones |> Map.add player { zones with Hand = card :: zones.Hand } }

let placeTypedMonsterInZoneWithStatsAndAttribute
    (state: GameState)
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
    : GameState =
    let card = monsterCardWithTypeAndAttribute name atk def level monsterType attribute
    registerCard name card.id

    let fieldMonster = {
        Card = card
        Position = position
        SummonedOnTurn = summonedOnTurn
        PositionChangedOnTurn = None
        AttackedOnTurn = None
        Modifications = []
    }

    let zones = state.Zones.[player]

    let updatedMonsterZones =
        zones.MonsterZones
        |> List.mapi (fun i existing -> if i = zoneIndex then Some fieldMonster else existing)

    { state with
        Zones =
            state.Zones
            |> Map.add player { zones with MonsterZones = updatedMonsterZones } }

let placeWindInsectMonsterInZoneWithStats
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (atk: int)
    (def: int)
    (summonedOnTurn: int)
    : GameState =
    placeTypedMonsterInZoneWithStatsAndAttribute state player zoneIndex position name atk def 4 Insect Wind summonedOnTurn

let placeEarthMonsterInZoneWithStats
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (atk: int)
    (def: int)
    (level: int)
    (summonedOnTurn: int)
    : GameState =
    placeTypedMonsterInZoneWithStatsAndAttribute state player zoneIndex position name atk def level Beast Earth summonedOnTurn

let placeBladeflyMonsterInZoneWithStats
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (summonedOnTurn: int)
    : GameState =
    let card = bladeflyCard name

    let fieldMonster = {
        Card = card
        Position = position
        SummonedOnTurn = summonedOnTurn
        PositionChangedOnTurn = None
        AttackedOnTurn = None
        Modifications = []
    }

    let zones = state.Zones.[player]

    let updatedMonsterZones =
        zones.MonsterZones
        |> List.mapi (fun i existing -> if i = zoneIndex then Some fieldMonster else existing)

    { state with
        Zones =
            state.Zones
            |> Map.add player { zones with MonsterZones = updatedMonsterZones } }

let spellTrapZoneAt (state: GameState) (player: PlayerId) (zoneIndex: int) : FieldSpellTrap option =
    state.Zones.[player].SpellTrapZones.[zoneIndex]

let fieldZoneAt (state: GameState) (player: PlayerId) : FieldSpellTrap option =
    state.Zones.[player].FieldZone

let placeSpellTrapInZone
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (name: string)
    (position: SpellTrapPosition)
    : GameState =
    let card = normalSpellCard name

    let fieldSpellTrap = {
        Card = card
        Position = position
        SetOnTurn = Some state.TurnNumber
        EquippedTo = None
        ActivatedOnTurn = None
    }

    let zones = state.Zones.[player]

    let updatedSpellTrapZones =
        zones.SpellTrapZones
        |> List.mapi (fun index existing -> if index = zoneIndex then Some fieldSpellTrap else existing)

    { state with
        Zones =
            state.Zones
            |> Map.add player { zones with SpellTrapZones = updatedSpellTrapZones } }

let placeFaceDownTrapInZone
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (name: string)
    (setOnTurn: int)
    : GameState =
    let card = trapCardForHand name

    let fieldSpellTrap = {
        Card = card
        Position = FaceDown
        SetOnTurn = Some setOnTurn
        EquippedTo = None
        ActivatedOnTurn = None
    }

    let zones = state.Zones.[player]

    let updatedSpellTrapZones =
        zones.SpellTrapZones
        |> List.mapi (fun index existing -> if index = zoneIndex then Some fieldSpellTrap else existing)

    { state with
        Zones =
            state.Zones
            |> Map.add player { zones with SpellTrapZones = updatedSpellTrapZones } }

let placeFaceUpTrapInZone
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (name: string)
    : GameState =
    let card = trapCardForHand name

    let fieldSpellTrap = {
        Card = card
        Position = FaceUp
        SetOnTurn = None
        EquippedTo = None
        ActivatedOnTurn = Some state.TurnNumber
    }

    let zones = state.Zones.[player]

    let updatedSpellTrapZones =
        zones.SpellTrapZones
        |> List.mapi (fun index existing -> if index = zoneIndex then Some fieldSpellTrap else existing)

    { state with
        Zones =
            state.Zones
            |> Map.add player { zones with SpellTrapZones = updatedSpellTrapZones } }

let placeFaceDownTestTrapInZone
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (trapName: string)
    (targetMonsterName: string)
    (setOnTurn: int)
    : GameState =
    let card =
        match trapName with
        | "Test Destroy" -> testDestroyTrapCard trapName targetMonsterName
        | "Test Reveal" -> testRevealTrapCard trapName targetMonsterName
        | _ -> failwith $"Unknown test trap: {trapName}"

    let fieldSpellTrap = {
        Card = card
        Position = FaceDown
        SetOnTurn = Some setOnTurn
        EquippedTo = None
        ActivatedOnTurn = None
    }

    let zones = state.Zones.[player]

    let updatedSpellTrapZones =
        zones.SpellTrapZones
        |> List.mapi (fun index existing -> if index = zoneIndex then Some fieldSpellTrap else existing)

    { state with
        Zones =
            state.Zones
            |> Map.add player { zones with SpellTrapZones = updatedSpellTrapZones } }

let placeFieldSpell
    (state: GameState)
    (player: PlayerId)
    (name: string)
    (position: SpellTrapPosition)
    : GameState =
    let card = fieldSpellCard name

    let fieldSpellTrap = {
        Card = card
        Position = position
        SetOnTurn = Some state.TurnNumber
        EquippedTo = None
        ActivatedOnTurn = None
    }

    let zones = state.Zones.[player]

    { state with
        Zones = state.Zones |> Map.add player { zones with FieldZone = Some fieldSpellTrap } }

let occupySpellTrapZones (state: GameState) (player: PlayerId) (zoneIndices: int list) : GameState =
    zoneIndices
    |> List.fold (fun current zoneIndex ->
        placeSpellTrapInZone current player zoneIndex $"Occupied{zoneIndex}" FaceDown) state

let hasSetSpellTrapAction (state: GameState) (cardId: CardId) =
    Duel.actions state |> List.contains (GameAction.Set cardId)

let hasActivateAction (state: GameState) (cardId: CardId) =
    Duel.actions state |> List.contains (Activate cardId)

let hasSpecialSummonAction (state: GameState) (cardId: CardId) =
    Duel.actions state |> List.contains (SpecialSummon cardId)

let hasSelectSpellTrapZoneChoice (state: GameState) (zoneIndex: int) =
    Duel.actions state |> List.contains (SelectTarget (Target.SpellTrapZone zoneIndex))

let pendingResolutionHasChoices (state: GameState) =
    state.PendingResolution.IsSome

/// <summary>Apply Pass until no FastActionWindow remains (leaves CardInput targeting alone).</summary>
let passThroughFastActionWindows (state: GameState) : GameState =
    let rec loop (current: GameState) =
        match current.PendingResolution with
        | Some (FastActionWindow _) ->
            match Duel.apply current Pass with
            | Ok next -> loop next
            | Error e -> failwith $"Expected Ok from Pass during fast-action window, got Error {e}"
        | Some (CardInput _)
        | None -> current

    loop state

let spellTrapZonePosition (state: GameState) (player: PlayerId) (zoneIndex: int) : SpellTrapPosition option =
    spellTrapZoneAt state player zoneIndex |> Option.map (fun spellTrap -> spellTrap.Position)

let findFieldSpellTrapByCardId (state: GameState) (cardId: CardId) : FieldSpellTrap option =
    state.Zones
    |> Map.toList
    |> List.tryPick (fun (_, zones) ->
        zones.SpellTrapZones
        |> List.tryPick (function
            | Some spellTrap when spellTrap.Card.id = cardId -> Some spellTrap
            | _ -> None)
        |> Option.orElse (
            match zones.FieldZone with
            | Some fieldSpell when fieldSpell.Card.id = cardId -> Some fieldSpell
            | _ -> None
        ))

let activatedOnTurnOf (state: GameState) (cardName: string) : int option =
    let cardId = lookupCardId cardName

    match findFieldSpellTrapByCardId state cardId with
    | Some spellTrap -> spellTrap.ActivatedOnTurn
    | None -> failwith $"Expected field spell/trap named {cardName}"

let setOnTurnOf (state: GameState) (cardName: string) : int option =
    let cardId = lookupCardId cardName

    match findFieldSpellTrapByCardId state cardId with
    | Some spellTrap -> spellTrap.SetOnTurn
    | None -> failwith $"Expected field spell/trap named {cardName}"

let fieldZonePosition (state: GameState) (player: PlayerId) : SpellTrapPosition option =
    fieldZoneAt state player |> Option.map (fun fieldSpell -> fieldSpell.Position)

let cardOnField (state: GameState) (cardName: string) : Card =
    let cardId = lookupCardId cardName

    match GameQueries.findCardLocation state cardId with
    | OnField (player, FieldZone.MonsterZone zoneIndex) ->
        match state.Zones.[player].MonsterZones.[zoneIndex] with
        | Some fieldMonster -> fieldMonster.Card
        | None -> failwith $"Expected card {cardName} in monster zone {zoneIndex}"
    | OnField (player, FieldZone.SpellTrapZone zoneIndex) ->
        match state.Zones.[player].SpellTrapZones.[zoneIndex] with
        | Some spellTrap -> spellTrap.Card
        | None -> failwith $"Expected card {cardName} in spell trap zone {zoneIndex}"
    | OnField (player, FieldSpellZone) ->
        match state.Zones.[player].FieldZone with
        | Some fieldSpell -> fieldSpell.Card
        | None -> failwith $"Expected card {cardName} in field zone"
    | location -> failwith $"Expected card {cardName} on field, got {location}"

let findCardByName (state: GameState) (cardName: string) : Card =
    let cardId = lookupCardId cardName

    match GameQueries.findCardLocation state cardId with
    | InHand player ->
        state.Zones.[player].Hand
        |> List.find (fun card -> card.id = cardId)
    | OnField _ -> cardOnField state cardName
    | location -> failwith $"Cannot find card {cardName} in hand or on field, got {location}"

let addNonMonsterToHand (state: GameState) (player: PlayerId) (name: string) : GameState =
    let card = blueMedicineCard name
    let zones = state.Zones.[player]

    { state with
        Zones = state.Zones |> Map.add player { zones with Hand = card :: zones.Hand } }

let setActivePlayerHandMonsters (state: GameState) (names: string list) : GameState =
    let player = state.ActivePlayer
    let zones = state.Zones.[player]
    let cards =
        names
        |> List.map (fun name -> vanillaMonster name 100 100 1 Warrior Earth)

    { state with
        Zones = state.Zones |> Map.add player { zones with Hand = cards } }

let countNormalSummonActions (state: GameState) =
    Duel.actions state |> List.filter (function NormalSummon _ -> true | _ -> false) |> List.length

let countSetMonsterActions (state: GameState) =
    let player = state.ActivePlayer
    let hand = state.Zones.[player].Hand

    Duel.actions state
    |> List.filter (function
        | GameAction.Set cardId ->
            hand
            |> List.tryFind (fun card -> card.id = cardId)
            |> Option.exists (fun card ->
                match card.info with
                | CardInfo.Monster _ -> true
                | CardInfo.Spell _ | CardInfo.Trap _ -> false)
        | _ -> false)
    |> List.length

let allAvailableActionsSucceed (state: GameState) =
    Duel.actions state
    |> List.forall (fun action ->
        match Duel.apply state action with
        | Ok _ -> true
        | Error _ -> false)

let mutable deckEntryList: CardDefinition list = []
let mutable randomDeckForTests: Card list = []

let cardName (card: Card) =
    match card.info with
    | CardInfo.Monster (name, _, _, _, _, _) -> name
    | CardInfo.Spell (name, _) | CardInfo.Trap (name, _) -> name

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
    registerCard (CardDefinition.name definition) card.id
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
        Modifications = []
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

    match definition with
    | CardDefinition.Monster monster ->
        if monster.Attack <> attack || monster.Defense <> defense then
            failwith
                $"Big Eye catalog stats are {monster.Attack}/{monster.Defense}, got {attack}/{defense}"
    | CardDefinition.Spell _ | CardDefinition.Trap _ -> failwith "Expected Big Eye monster definition"

    placeBigEyeMonsterInZone state player zoneIndex summonedOnTurn

let placeBigEyeMonster (state: GameState) (player: PlayerId) (zoneIndex: int) (summonedOnTurn: int) : GameState =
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
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (summonedOnTurn: int)
    (card: Card)
    : GameState =
    let fieldMonster = {
        Card = card
        Position = position
        SummonedOnTurn = summonedOnTurn
        PositionChangedOnTurn = None
        AttackedOnTurn = None
        Modifications = []
    }

    let zones = state.Zones.[player]

    let updatedMonsterZones =
        zones.MonsterZones
        |> List.mapi (fun index existing -> if index = zoneIndex then Some fieldMonster else existing)

    { state with
        Zones =
            state.Zones
            |> Map.add player { zones with MonsterZones = updatedMonsterZones } }

let placeCrassClownInZone
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (summonedOnTurn: int)
    : GameState =
    placeCatalogMonsterInZoneWithCard state player zoneIndex position summonedOnTurn (crassClownCard ())

let placeDreamClownInZone
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (summonedOnTurn: int)
    : GameState =
    placeCatalogMonsterInZoneWithCard state player zoneIndex position summonedOnTurn (dreamClownCard ())

let manEaterBugCard () : Card =
    catalogCard "ManEaterBug" "Man-Eater Bug"

let placeManEaterBugInZone
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (summonedOnTurn: int)
    : GameState =
    placeCatalogMonsterInZoneWithCard state player zoneIndex position summonedOnTurn (manEaterBugCard ())

let reaperOfTheCardsCard () : Card =
    catalogCard "ReaperOfTheCards" "Reaper of the Cards"

let placeReaperOfTheCardsInZone
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (summonedOnTurn: int)
    : GameState =
    placeCatalogMonsterInZoneWithCard state player zoneIndex position summonedOnTurn (reaperOfTheCardsCard ())

let skelengelCard () : Card =
    catalogCard "Skelengel" "Skelengel"

let placeSkelengelInZone
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (summonedOnTurn: int)
    : GameState =
    placeCatalogMonsterInZoneWithCard state player zoneIndex position summonedOnTurn (skelengelCard ())

let theWickedWormBeastCard () : Card =
    catalogCard "TheWickedWormBeast" "The Wicked Worm Beast"

let placeTheWickedWormBeastInZone
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (summonedOnTurn: int)
    : GameState =
    placeCatalogMonsterInZoneWithCard state player zoneIndex position summonedOnTurn (theWickedWormBeastCard ())

let placeBuffFlipLookReorderMonsterInZone
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (summonedOnTurn: int)
    : GameState =
    placeCatalogMonsterInZoneWithCard state player zoneIndex position summonedOnTurn (buffFlipLookReorderCard name)

let placeSelfReturnerInZone
    (state: GameState)
    (player: PlayerId)
    (zoneIndex: int)
    (position: Position)
    (name: string)
    (summonedOnTurn: int)
    : GameState =
    placeCatalogMonsterInZoneWithCard state player zoneIndex position summonedOnTurn (selfReturnerCard name)

let playerHasCardInHand (state: GameState) (player: PlayerId) (cardName: string) : bool =
    let cardId = lookupCardId cardName

    state.Zones.[player].Hand
    |> List.exists (fun card -> card.id = cardId)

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
    match state.PendingResolution with
    | Some (CardInput (sourceCardId, _, _)) -> Some sourceCardId
    | Some (FastActionWindow _)
    | None -> battleResolvingCardId state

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

let onlySelectTargetCardActions (state: GameState) =
    Duel.actions state
    |> List.forall (function
        | SelectTarget (Target.Card _) -> true
        | _ -> false)

let hasSelectTargetCardAction (state: GameState) (cardName: string) =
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
                match card.info with
                | CardInfo.Monster (name, _, _, _, _, _) -> name = featuredName
                | CardInfo.Spell (name, _) | CardInfo.Trap (name, _) -> name = featuredName)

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
        Chain = Chain.Empty
        AdditionalVisibility = []
    }
