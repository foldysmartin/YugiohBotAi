module YugiohBot.Tests.Property.EngineInvariants

open global.FsCheck
open global.FsCheck.Xunit
open global.Xunit
open YugiohBot.CardEffects.Monster
open YugiohBot.Cards
open YugiohBot.Board
open YugiohBot.ValueObjects
open YugiohBot.Duel
open YugiohBot.GameLoop
open YugiohBot.RandomPlayer

type private FieldMonster = Board.FieldMonster
type private FieldSpellTrap = Board.FieldSpellTrap
type private PlayerZones = Board.PlayerZones

module private Helpers =

    let positiveSeed (seed: int) = abs seed

    let makeDeck (size: int) : Card list =
        List.init size (fun index ->
            let definition = List.item (index % Cards.all.Length) Cards.all
            Cards.instantiate definition)

    let firstPlayer (seed: int) : PlayerId =
        if seed % 2 = 0 then Player1 else Player2

    let mutable private cardBag: Map<CardId, Card> = Map.empty

    let clearCardBag () =
        cardBag <- Map.empty

    let createSeededGame (seed: int) : DuelState =
        clearCardBag ()
        let rng = System.Random(positiveSeed seed)
        let deck = makeDeck 10

        match Duel.createGame rng (firstPlayer seed) deck deck with
        | Ok state -> state
        | Error error -> failwith $"createGame failed: {error}"

    let zoneCardCount (zones: PlayerZones) : int =
        zones.Hand.Length
        + zones.Deck.Length
        + zones.Graveyard.Length
        + (zones.MonsterZones |> ZoneRow.indexed |> List.length)
        + (zones.SpellTrapZones |> ZoneRow.indexed |> List.length)
        + (if zones.FieldZone.IsSome then 1 else 0)

    let cardCounts (state: DuelState) : PlayerPair<int> =
        state.Board.Zones |> PlayerPair.map zoneCardCount

    let pickFirstListedAction (state: DuelState) : Action option =
        let listed = Duel.actions state

        if List.isEmpty listed then
            None
        else
            Some listed.[0]

    let rec walkFirstLegal (state: DuelState) (stepsRemaining: int) : DuelState =
        if stepsRemaining <= 0 || state.Board.GameOver.IsSome then
            state
        else
            match pickFirstListedAction state with
            | None -> state
            | Some action ->
                let next = RandomPlay.applyListedAction state action
                walkFirstLegal next (stepsRemaining - 1)

    let assertListedActionsSucceed (state: DuelState) =
        for action in Duel.actions state do
            match Duel.apply state action with
            | Ok _ -> ()
            | Error error -> failwith $"actions listed {action} but apply returned {error}"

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

    let buildMonsterWithModifications attack defense modifications : FieldMonster =
        let card = create "PropertyMonster" attack defense 4 Warrior Earth |> build

        {
            Card = card.Data
            Position = FaceUpAttack
            SummonedOnTurn = 1
            PositionChangedOnTurn = None
            AttackedOnTurn = None
            Modifications = modifications
        }

    let forestDefinition =
        Cards.all
        |> List.find (function
            | CardDefinition.Spell spell when spell.Key = "Forest" -> true
            | _ -> false)

    let rememberCard (card: Card) =
        cardBag <- cardBag |> Map.add card.Data.id card

    let instantiateForest (displayName: string) : Card =
        let card = Cards.instantiate forestDefinition

        let updated =
            match card.Data.info with
            | CardInfo.Spell (_, spellType) ->
                { card with Data = { card.Data with info = CardInfo.Spell (displayName, spellType) } }
            | _ -> card

        rememberCard updated
        updated

    let private cardDataById (zones: PlayerPair<PlayerZones>) (visibility: Board.AdditionalVisibility list) : Map<CardId, CardData> =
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

    let private cardsFromExistingEffects (state: DuelState) (zones: PlayerPair<PlayerZones>) : Card list =
        let dataById = cardDataById zones state.Board.AdditionalVisibility

        state.Effects
        |> Map.toList
        |> List.choose (fun (cardId, effects) ->
            match Map.tryFind cardId dataById with
            | Some data -> Some { Data = data; Effects = effects }
            | None -> None)

    let private rebindZones (state: DuelState) (zones: PlayerPair<PlayerZones>) : DuelState =
        let board =
            Board.create
                state.Board.PlayerTurn
                state.Board.TurnNumber
                state.Board.Phase
                zones
                state.Board.LifePoints
            |> fun created ->
                {
                    created with
                        GameOver = state.Board.GameOver
                        Chain = state.Board.Chain
                        AdditionalVisibility = state.Board.AdditionalVisibility
                }

        let skeleton =
            {
                Board = board
                RecentEvents = state.RecentEvents
                AnsweringPlayer = state.AnsweringPlayer
                PendingResolution = state.PendingResolution
                Chain = state.Chain
                Effects = Map.empty
            }

        let allCards =
            cardsFromExistingEffects state zones
            |> List.fold (fun map card -> Map.add card.Data.id card map) cardBag
            |> Map.toList
            |> List.map snd

        match Duel.createOnGoingGame (System.Random(0)) allCards [] skeleton with
        | Ok rebound -> rebound
        | Error error -> failwith $"createOnGoingGame invariant fixture rebind failed: {error}"

    let setForestInFieldZone (state: DuelState) (displayName: string) (position: SpellTrapPosition) : DuelState =
        let spell = instantiateForest displayName
        let player = Duel.answeringPlayer state
        let zones = PlayerPair.get player state.Board.Zones

        let fieldSpellTrap: FieldSpellTrap = {
            Card = spell.Data
            Position = position
            SetOnTurn = Some (Positive.value state.Board.TurnNumber)
            EquippedTo = None
            ActivatedOnTurn = None
        }

        rebindZones state (PlayerPair.set player ({ zones with FieldZone = Some fieldSpellTrap }) state.Board.Zones)

    let addForestToHand (state: DuelState) (displayName: string) : DuelState =
        let spell = instantiateForest displayName
        let player = Duel.answeringPlayer state
        let zones = PlayerPair.get player state.Board.Zones

        rebindZones state (PlayerPair.set player ({ zones with Hand = spell.Data :: zones.Hand }) state.Board.Zones)

[<Property(MaxTest = 100)>]
let ``Destroyed removes exactly one field occupant`` (seed: int) =
    let state =
        let gameState = Helpers.createSeededGame seed
        let withField = Helpers.setForestInFieldZone gameState "OldField" SpellTrapPosition.FaceUp
        Helpers.addForestToHand withField "NewField"

    let player = Duel.answeringPlayer state
    let zones = PlayerPair.get player state.Board.Zones
    let oldCardId = zones.FieldZone.Value.Card.id
    let beforeCount = Helpers.zoneCardCount zones
    let newCardId = (PlayerPair.get player state.Board.Zones).Hand |> List.head |> fun card -> card.id

    let afterState = RandomPlay.applyListedAction state (Action.Set newCardId)

    let afterZones = PlayerPair.get player afterState.Board.Zones
    let afterCount = Helpers.zoneCardCount afterZones

    Assert.Equal(beforeCount, afterCount)
    Assert.True(afterZones.FieldZone.Value.Card.id = newCardId)
    Assert.True(afterZones.Graveyard |> List.exists (fun card -> card.id = oldCardId))

    true

[<Property(MaxTest = 200)>]
let ``every listed action is applicable`` (seed: int) =
    let state = Helpers.createSeededGame seed
    let finalState = Helpers.walkFirstLegal state 40

    if finalState.Board.GameOver.IsNone then
        Helpers.assertListedActionsSucceed finalState

    true

[<Property(MaxTest = 200)>]
let ``card count is conserved`` (seed: int) =
    let mutable state = Helpers.createSeededGame seed
    let initialCounts = Helpers.cardCounts state

    for _ in 1..40 do
        if state.Board.GameOver.IsNone then
            match Helpers.pickFirstListedAction state with
            | None -> ()
            | Some action ->
                state <- RandomPlay.applyListedAction state action
                let nextCounts = Helpers.cardCounts state

                if nextCounts <> initialCounts then
                    failwith $"Card count changed from {initialCounts} to {nextCounts} after {action}"

    true

[<Property(MaxTest = 50)>]
let ``random duel always terminates`` (seed: int) =
    let rng = System.Random(Helpers.positiveSeed seed)
    let state = Helpers.createSeededGame seed

    let finalState, winner, _reason =
        GameLoop.runDuel (fun _ -> RandomPlayer.create rng) state

    Assert.True(finalState.Board.GameOver.IsSome)

    match finalState.Board.GameOver with
    | Some (w, _) -> Assert.Equal(winner, w)
    | None -> failwith "runDuel finished without GameOver"

[<Property(MaxTest = 200)>]
let ``every action listed along a random legal walk applies`` (seed: int) =
    let rng, start = RandomPlay.createSeededRandomDuel seed

    RandomPlay.randomLegalWalk rng start 150
    |> List.iter Helpers.assertListedActionsSucceed

    true

[<Property(MaxTest = 100)>]
let ``legal action sequences never throw`` (seed: int) =
    let _ = Helpers.walkFirstLegal (Helpers.createSeededGame seed) 60
    true

[<Property(MaxTest = 200)>]
let ``monsterStats never returns negative values`` (attack, defense, attackModifier, defenseModifier) =
    let attack = abs attack % 10000
    let defense = abs defense % 10000
    let attackModifier = attackModifier % 4000 - 2000
    let defenseModifier = defenseModifier % 4000 - 2000

    let monster =
        Helpers.buildMonsterWithModifications
            attack
            defense
            (Helpers.modificationsFromShorthand attackModifier defenseModifier)

    let effectiveAttack, effectiveDefense = BoardQueries.monsterStats monster

    effectiveAttack >= 0 && effectiveDefense >= 0

[<Property(MaxTest = 100)>]
let ``event history is the newest-first record read oldest first`` (seed: int) =
    let rng = System.Random(Helpers.positiveSeed seed)
    let state = RandomPlay.randomLegalWalk rng (Helpers.createSeededGame seed) 40 |> List.last
    let history = Duel.eventHistory state

    Assert.Equal<Event list>(List.rev state.RecentEvents, history)
    Assert.Equal(Some EnterDrawPhase, List.tryHead history)

    true

[<Property(MaxTest = 100)>]
let ``turn number is at least one and rises by exactly one per TurnEnded`` (seed: int) =
    let rng = System.Random(Helpers.positiveSeed seed)
    let state = RandomPlay.randomLegalWalk rng (Helpers.createSeededGame seed) 60 |> List.last
    let turnsEnded = Duel.eventHistory state |> List.filter ((=) TurnEnded) |> List.length

    Positive.value state.Board.TurnNumber >= 1
    && Positive.value state.Board.TurnNumber = 1 + turnsEnded

[<Property(MaxTest = 300)>]
let ``no listed target is a monster marked for destruction by battle`` (seed: int) =
    let rng, start = RandomPlay.createSeededRandomDuel seed

    let markedForBattleDestruction (state: DuelState) : CardId list =
        match state.Board.Phase with
        | BattlePhase (BattleStep.Damage (_, DamageTiming.AfterDamageCalculation (_, destroyed))) -> List.ofArray destroyed
        | _ -> []

    let targetsAMarkedMonster (state: DuelState) : bool =
        let marked = markedForBattleDestruction state

        Duel.actions state
        |> List.exists (function
            | SelectTarget (Target.Card cardId) -> List.contains cardId marked
            | _ -> false)

    RandomPlay.randomLegalWalk rng start 150
    |> List.exists targetsAMarkedMonster
    |> not
