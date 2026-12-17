module YugiohBot.Tests.Property.PlayerViewInvariants

open global.FsCheck.Xunit
open YugiohBot.Board
open YugiohBot.Board.Board
open YugiohBot.Duel
open YugiohBot.PlayerView
open YugiohBot.Tests.StepDefinitions

/// Projections of engine-produced states: random legal play from Duel.createGame with random
/// catalog decks, every visited state, seen by both players.
module private Observed =
    let private walkLength = 150

    [<NoEquality; NoComparison>]
    type Observation = {
        Viewer: PlayerId
        State: DuelState
        View: PlayerState
    }

    let observations (seed: int) : Observation list =
        let rng, deck1, deck2 = StepHelpers.buildSeededRandomDecks (abs seed)

        let start =
            match Duel.createGame rng (StepHelpers.randomFirstPlayer rng) deck1 deck2 with
            | Ok state -> state
            | Error error -> failwith $"createGame failed: {error}"

        RandomPlay.randomLegalWalk rng start walkLength
        |> List.collect (fun state ->
            [ Player1; Player2 ]
            |> List.map (fun viewer -> { Viewer = viewer; State = state; View = PlayerView.project viewer state }))

    let opponentOf =
        function
        | Player1 -> Player2
        | Player2 -> Player1

    let opponentZones (observation: Observation) : PlayerZones =
        PlayerPair.get (opponentOf observation.Viewer) observation.State.Board.Zones

    let privateLooksOf (player: PlayerId) (board: BoardState) : CardData list =
        board.AdditionalVisibility
        |> List.filter (fun entry -> entry.scope = Private player)
        |> List.map (fun entry -> entry.card)

    /// Ids of the opponent's cards the viewer may not see (spec §11.2 / §12.2).
    let hiddenCardIds (observation: Observation) : Set<CardId> =
        let board = observation.State.Board
        let zones = opponentZones observation

        let visibleToViewer =
            board.AdditionalVisibility
            |> List.filter (fun entry -> entry.scope = Public || entry.scope = Private observation.Viewer)
            |> List.map (fun entry -> entry.card.id)
            |> Set.ofList

        let publiclyRevealed =
            board.AdditionalVisibility
            |> List.filter (fun entry -> entry.scope = Public)
            |> List.map (fun entry -> entry.card.id)
            |> Set.ofList

        let faceDownMonsters =
            zones.MonsterZones
            |> ZoneRow.choose (fun monster -> if monster.Position = FaceDownDefense then Some monster.Card else None)

        let faceDownSpellTraps =
            (zones.SpellTrapZones |> ZoneRow.choose Some) @ Option.toList zones.FieldZone
            |> List.filter (fun spellTrap -> spellTrap.Position = FaceDown)
            |> List.map (fun spellTrap -> spellTrap.Card)

        let unseenHand = zones.Hand |> List.filter (fun card -> not (visibleToViewer.Contains card.id))
        let unrevealedFaceDown = faceDownMonsters @ faceDownSpellTraps |> List.filter (fun card -> not (publiclyRevealed.Contains card.id))

        unseenHand @ zones.Deck @ privateLooksOf (opponentOf observation.Viewer) board @ unrevealedFaceDown
        |> List.map (fun card -> card.id)
        |> Set.ofList

    let isPhaseOrDamageTiming (event: Event) =
        match event with
        | Event.EnterDrawPhase
        | Event.EnterMainPhase1
        | Event.EnterBattlePhaseStart
        | Event.EnterBattleStep
        | Event.EnterBattlePhaseEnd
        | Event.EnterMainPhase2
        | Event.EnterEndPhase
        | Event.EnterStartOfDamageStep _
        | Event.EnterBeforeDamageCalculation _
        | Event.EnterDamageCalculation _
        | Event.EnterAfterDamageCalculation _
        | Event.EnterEndOfDamageStep _ -> true
        | _ -> false

    let holdsForAll (check: Observation -> bool) (seed: int) =
        observations seed |> List.forall check

[<Property(MaxTest = 30)>]
let ``no hidden card's data appears anywhere in the view`` (seed: int) =
    seed
    |> Observed.holdsForAll (fun observation ->
        let hidden = Observed.hiddenCardIds observation

        PlayerViewCards.all observation.View
        |> List.forall (fun card -> not (hidden.Contains card.id)))

[<Property(MaxTest = 30)>]
let ``the opponent's deck count includes their pending look`` (seed: int) =
    seed
    |> Observed.holdsForAll (fun observation ->
        let opponent = Observed.opponentOf observation.Viewer
        let expected = (Observed.opponentZones observation).Deck.Length + (Observed.privateLooksOf opponent observation.State.Board).Length
        observation.View.OpponentZones.DeckCount = expected)

[<Property(MaxTest = 30)>]
let ``the opponent's hand count is their hand size`` (seed: int) =
    seed
    |> Observed.holdsForAll (fun observation ->
        observation.View.OpponentZones.Hand.Count = (Observed.opponentZones observation).Hand.Length)

[<Property(MaxTest = 30)>]
let ``the viewer is looking at exactly their private visibility entries`` (seed: int) =
    seed
    |> Observed.holdsForAll (fun observation ->
        observation.View.ViewerZones.Deck.LookingAt = Observed.privateLooksOf observation.Viewer observation.State.Board)

[<Property(MaxTest = 30)>]
let ``project is deterministic`` (seed: int) =
    seed
    |> Observed.holdsForAll (fun observation ->
        PlayerView.project observation.Viewer observation.State = observation.View)

[<Property(MaxTest = 30)>]
let ``every board-changing event is observed once`` (seed: int) =
    seed
    |> Observed.holdsForAll (fun observation ->
        let projectedKinds =
            Duel.eventHistory observation.State
            |> List.filter (Observed.isPhaseOrDamageTiming >> not)

        projectedKinds.Length = observation.View.EventHistory.Length)
