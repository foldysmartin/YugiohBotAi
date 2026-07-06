module YugiohBot.Tests.Property.EngineInvariants

open FsCheck
open FsCheck.Xunit
open Xunit
open YugiohBot.Cards
open YugiohBot.Duel
open YugiohBot.GameLoop
open YugiohBot.RandomPlayer

module private Helpers =

    let positiveSeed (seed: int) = abs seed

    let makeDeck (size: int) : Card list =
        List.init size (fun index ->
            let definition = List.item (index % Cards.all.Length) Cards.all
            Cards.instantiate definition)

    let firstPlayer (seed: int) : PlayerId =
        if seed % 2 = 0 then Player1 else Player2

    let createSeededGame (seed: int) : GameState =
        let rng = System.Random(positiveSeed seed)
        let deck = makeDeck 10

        match createGame rng (firstPlayer seed) deck deck with
        | Ok state -> state
        | Error error -> failwith $"createGame failed: {error}"

    let zoneCardCount (zones: PlayerZones) : int =
        zones.Hand.Length
        + zones.Deck.Length
        + zones.Graveyard.Length
        + (zones.MonsterZones |> List.choose id |> List.length)

    let cardCounts (state: GameState) : Map<PlayerId, int> =
        state.Zones |> Map.map (fun _ zones -> zoneCardCount zones)

    let pickFirstListedAction (state: GameState) : GameAction option =
        let listed = actions state

        if List.isEmpty listed then
            None
        else
            Some listed.[0]

    let applyListedAction (state: GameState) (action: GameAction) : GameState =
        match apply state action with
        | Ok next -> next
        | Error error -> failwith $"Listed action {action} failed: {error}"

    let rec walkFirstLegal (state: GameState) (stepsRemaining: int) : GameState =
        if stepsRemaining <= 0 || state.GameOver.IsSome then
            state
        else
            match pickFirstListedAction state with
            | None -> state
            | Some action ->
                let next = applyListedAction state action
                walkFirstLegal next (stepsRemaining - 1)

    let assertListedActionsSucceed (state: GameState) =
        for action in actions state do
            match apply state action with
            | Ok _ -> ()
            | Error error -> failwith $"actions listed {action} but apply returned {error}"

[<Property(MaxTest = 200)>]
let ``every listed action is applicable`` (seed: int) =
    let state = Helpers.createSeededGame seed
    let finalState = Helpers.walkFirstLegal state 40

    if finalState.GameOver.IsNone then
        Helpers.assertListedActionsSucceed finalState

    true

[<Property(MaxTest = 200)>]
let ``card count is conserved`` (seed: int) =
    let mutable state = Helpers.createSeededGame seed
    let initialCounts = Helpers.cardCounts state

    for _ in 1..40 do
        if state.GameOver.IsNone then
            match Helpers.pickFirstListedAction state with
            | None -> ()
            | Some action ->
                state <- Helpers.applyListedAction state action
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

    Assert.True(finalState.GameOver.IsSome)

    match finalState.GameOver with
    | Some (w, _) -> Assert.Equal(winner, w)
    | None -> failwith "runDuel finished without GameOver"

[<Property(MaxTest = 100)>]
let ``legal action sequences never throw`` (seed: int) =
    let _ = Helpers.walkFirstLegal (Helpers.createSeededGame seed) 60
    true
