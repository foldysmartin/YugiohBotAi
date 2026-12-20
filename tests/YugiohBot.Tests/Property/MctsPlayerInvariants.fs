module YugiohBot.Tests.Property.MctsPlayerInvariants

open global.FsCheck.Xunit
open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.MctsPlayer
open YugiohBot.PlayerView
open YugiohBot.Tests.StepDefinitions

/// Observations of engine-produced states by both players.
module private Observed =
    let private walkLength = 150

    let views (seed: int) : (PlayerId * PlayerState) list =
        let rng, start = RandomPlay.createSeededRandomDuel seed

        RandomPlay.randomLegalWalk rng start walkLength
        |> List.collect (fun state -> [ Player1; Player2 ] |> List.map (fun viewer -> viewer, PlayerView.project viewer state))

    let holdsForAll (check: PlayerId -> PlayerState -> bool) (seed: int) =
        views seed |> List.forall (fun (viewer, view) -> check viewer view)

    let endedWith (winner: PlayerId) (view: PlayerState) : PlayerState =
        { view with GameOver = Some(winner, GameEndReason.LifePointsDepleted(StepHelpers.opponentOf winner)) }

[<Property(MaxTest = 30)>]
let ``an ongoing duel scores strictly between loss and win`` (seed: int) =
    seed
    |> Observed.holdsForAll (fun viewer view ->
        let reward = MctsPlayer.evaluate viewer { view with GameOver = None } |> Reward.value
        -1.0 < reward && reward < 1.0)

[<Property(MaxTest = 30)>]
let ``the winner scores 1 and the loser scores -1`` (seed: int) =
    seed
    |> Observed.holdsForAll (fun viewer view ->
        let opponent = StepHelpers.opponentOf viewer
        let won = Observed.endedWith viewer view
        let lost = Observed.endedWith opponent view

        Reward.value (MctsPlayer.evaluate viewer won) = 1.0
        && Reward.value (MctsPlayer.evaluate viewer lost) = -1.0)

[<Property(MaxTest = 30)>]
let ``evaluate is deterministic`` (seed: int) =
    seed
    |> Observed.holdsForAll (fun viewer view ->
        MctsPlayer.evaluate viewer view = MctsPlayer.evaluate viewer view)

[<Property(MaxTest = 30)>]
let ``more viewer life points score higher, everything else equal`` (seed: int) (extraLifePoints: FsCheck.PositiveInt) =
    seed
    |> Observed.holdsForAll (fun viewer view ->
        let ongoing = { view with GameOver = None }

        let ahead =
            { ongoing with LifePoints = PlayerPair.update viewer ((+) extraLifePoints.Get) ongoing.LifePoints }

        Reward.value (MctsPlayer.evaluate viewer ahead) >= Reward.value (MctsPlayer.evaluate viewer ongoing))

[<Property(MaxTest = 30)>]
let ``a life point lead scores strictly higher than the same board without it`` (seed: int) =
    seed
    |> Observed.holdsForAll (fun viewer view ->
        let level = { view with GameOver = None; LifePoints = PlayerPair.map (fun _ -> 4000) view.LifePoints }
        let ahead = { level with LifePoints = PlayerPair.update viewer ((+) 100) level.LifePoints }

        Reward.value (MctsPlayer.evaluate viewer ahead) > Reward.value (MctsPlayer.evaluate viewer level))

/// Matches between a searching agent and a random agent on seeded random decks.
module private SearchMatch =
    /// Short decks end a match by deck-out within a few turns, which keeps searched matches fast.
    let private deckSize = 12

    let private randomAgent (seed: int) : Agent =
        let rng = System.Random seed
        fun _ observation legal -> YugiohBot.RandomPlayer.RandomPlayer.create rng observation legal

    /// Builds the decks once (card ids are fresh on every build) and returns a function that plays
    /// the match with new agents each time. The searcher takes the seat the seed picks.
    let prepare (iterations: int) (worlds: int) (seed: int) : unit -> MatchResult =
        let rng, deck1, deck2 = StepHelpers.buildSeededRandomDecks (abs seed)
        let firstPlayer = StepHelpers.randomFirstPlayer rng
        let searcher = StepHelpers.randomFirstPlayer rng

        let seat (player: PlayerId) (deck: Card list) : Seat =
            { Deck = List.truncate deckSize deck
              Agent =
                if player = searcher then
                    MctsPlayer.createAgent (StepHelpers.searchConfig iterations worlds seed)
                else
                    randomAgent seed }

        fun () ->
            let setup =
                { Seed = seed
                  FirstPlayer = firstPlayer
                  Seats = { Player1 = seat Player1 deck1; Player2 = seat Player2 deck2 } }

            match MctsPlayer.runMatch setup with
            | Ok result -> result
            | Error error -> failwith $"Match setup failed: {error}"

    let play (iterations: int) (worlds: int) (seed: int) : MatchResult = prepare iterations worlds seed ()

    /// Plays the same match twice and compares winners and full event histories.
    let replaysIdentically (iterations: int) (worlds: int) (seed: int) : bool =
        let playMatch = prepare iterations worlds seed
        let first = playMatch ()
        let second = playMatch ()

        first.Winner = second.Winner
        && Duel.eventHistory first.FinalState = Duel.eventHistory second.FinalState

[<Property(MaxTest = 5)>]
let ``a searching agent only ever returns legal actions`` (seed: int) =
    // runMatch raises InvalidOperationException on an illegal action, which fails the property.
    let result = SearchMatch.play 10 2 seed
    result.FinalState.Board.GameOver = Some(result.Winner, result.Reason)

[<Property(MaxTest = 3)>]
let ``a single-world search picks the same legal actions when replayed`` (seed: int) =
    SearchMatch.replaysIdentically 10 1 seed

[<Property(MaxTest = 3)>]
let ``a search over parallel worlds picks the same legal actions when replayed`` (seed: int) =
    SearchMatch.replaysIdentically 8 3 seed
