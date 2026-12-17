namespace YugiohBot.Tests.StepDefinitions

open TickSpec
open global.Xunit
open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.MctsPlayer
open YugiohBot.RandomPlayer
open YugiohBot.ValueObjects
open StepHelpers

type MctsMatchSteps() =
    let mutable player1Deck: Card list = []
    let mutable player2Deck: Card list = []
    let mutable matchOutcome: Result<MatchResult, SetupError> option = None
    let mutable replayOutcome: Result<MatchResult, SetupError> option = None
    let mutable matchFailure: exn option = None
    let mutable lastSetup: (int * PlayerId * (int -> Agent)) option = None
    let mutable unplayableAction: Action option = None
    let mutable searchedChoice: Action option = None

    let randomAgentFor (seed: int) : Agent =
        let rng = System.Random seed
        fun _ observation legal -> RandomPlayer.create rng observation legal

    let illegalAgent: Agent = fun _ _ _ -> EnterBattlePhase

    let play (seed: int) (firstPlayer: PlayerId) (agentFor: int -> Agent) =
        MctsPlayer.runMatch
            { Seed = seed
              FirstPlayer = firstPlayer
              Seats =
                { Player1 = { Deck = player1Deck; Agent = agentFor 1 }
                  Player2 = { Deck = player2Deck; Agent = agentFor 2 } } }

    let requireResult (outcome: Result<MatchResult, SetupError> option) =
        match outcome with
        | Some(Ok result) -> result
        | Some(Error error) -> failwith $"Match setup failed: {error}"
        | None -> failwith "No match was played"

    [<Given>]
    member _.``two random decks for a match with seed (.*)`` (seed) =
        let _, deck1, deck2 = buildSeededRandomDecks (int seed)
        player1Deck <- deck1
        player2Deck <- deck2

    [<Given>]
    member _.``two random decks of (.*) cards for a match with seed (.*)`` (count, seed) =
        let _, deck1, deck2 = buildSeededRandomDecks (int seed)
        player1Deck <- List.truncate (int count) deck1
        player2Deck <- List.truncate (int count) deck2

    [<Given>]
    member _.``player (.*) has a deck of (.*) cards for a match`` (player, count) =
        let playerId = parsePlayer player

        let deck =
            makeDeck (if playerId = Player1 then "P1MatchCard" else "P2MatchCard") (int count)

        match playerId with
        | Player1 -> player1Deck <- deck
        | Player2 -> player2Deck <- deck

    [<When>]
    member _.``a match is played with random agents, match seed (.*) and player (.*) going first``(seed, player) =
        let agentFor side = randomAgentFor (int seed * 10 + side)
        let firstPlayer = parsePlayer player
        lastSetup <- Some(int seed, firstPlayer, agentFor)
        matchOutcome <- Some(play (int seed) firstPlayer agentFor)

    [<When>]
    member _.``a match is played with a searching agent as player (.*) against a random agent, match seed (.*)``(player, seed) =
        let searcher = parsePlayer player
        let searcherSide = if searcher = Player1 then 1 else 2

        let agentFor side =
            if side = searcherSide then
                MctsPlayer.createAgent (searchConfig 10 2 (int seed))
            else
                randomAgentFor (int seed * 10 + side)

        lastSetup <- Some(int seed, Player1, agentFor)
        matchOutcome <- Some(play (int seed) Player1 agentFor)

    [<When>]
    member _.``the same match is played again`` () =
        match lastSetup with
        | Some(seed, firstPlayer, agentFor) -> replayOutcome <- Some(play seed firstPlayer agentFor)
        | None -> failwith "No match was played"

    [<When>]
    member _.``a match is played with an agent that returns an illegal action`` () =
        matchFailure <-
            try
                play 1 Player1 (fun _ -> illegalAgent) |> ignore
                None
            with ex -> Some ex

    [<When>]
    member _.``a searching agent is asked to choose between an action no world can apply and the real legal actions``
        ()
        =
        // A real Handle only comes from runMatch, so a recording agent keeps the first decision with
        // a choice and the search is asked about it afterwards. No card has this id, so applying the
        // action fails in every sampled world.
        let unplayable = NormalSummon(System.Guid.NewGuid())
        let recorded = ref None

        let recordingAgent side : Agent =
            let random = randomAgentFor side

            fun handle observation legal ->
                if recorded.Value.IsNone && List.length legal > 1 then
                    recorded.Value <- Some(handle, observation, legal)

                random handle observation legal

        play 7 Player1 recordingAgent |> ignore

        match recorded.Value with
        | Some(handle, observation, legal) ->
            let search = MctsPlayer.createAgent (searchConfig 4 2 7)
            unplayableAction <- Some unplayable
            searchedChoice <- Some(search handle observation (unplayable :: legal))
        | None -> failwith "The match had no decision with a choice"

    [<Then>]
    member _.``the match has a winner and the final state is game over`` () =
        let result = requireResult matchOutcome
        Assert.Equal(Some(result.Winner, result.Reason), result.FinalState.Board.GameOver)

    [<Then>]
    member _.``both matches have the same winner and the same event history`` () =
        let first = requireResult matchOutcome
        let second = requireResult replayOutcome
        Assert.Equal(first.Winner, second.Winner)
        Assert.True(Duel.eventHistory first.FinalState = Duel.eventHistory second.FinalState)

    [<Then>]
    member _.``the match setup fails with a deck too small error for player 1`` () =
        match matchOutcome with
        | Some(Error(DeckTooSmall(Player1, _, _))) -> ()
        | other -> failwith $"Expected DeckTooSmall for player 1, got {other}"

    [<Then>]
    member _.``the match fails naming the action and the legal list`` () =
        match matchFailure with
        | Some(:? System.InvalidOperationException as ex) ->
            Assert.Contains("EnterBattlePhase", ex.Message)
            Assert.Contains("legal", ex.Message)
        | Some other -> failwith $"Expected InvalidOperationException, got {other}"
        | None -> failwith "Expected the match to fail"

    [<Then>]
    member _.``it returns the action no world can apply`` () =
        Assert.Equal(unplayableAction, searchedChoice)

    [<Then>]
    member _.``the default search config has (.*) iterations per decision, (.*) worlds and seed (.*)``
        (iterations: int, worlds: int, seed: int)
        =
        let config = MctsPlayer.defaultConfig
        Assert.Equal(iterations, Positive.value config.IterationsPerDecision)
        Assert.Equal(worlds, Positive.value config.WorldsPerDecision)
        Assert.Equal(seed, config.Seed)
