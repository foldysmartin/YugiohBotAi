namespace YugiohBot.Tests.StepDefinitions

open TickSpec
open global.Xunit
open YugiohBot.Cards
open YugiohBot.Duel
open StepHelpers

type CardsSteps() =
    let mutable buildResult: Result<Card list, DeckError> option = None
    let mutable buildRandomResult: Result<Card list, DeckError> option = None
    let mutable state: GameState option = None

    let requireState () =
        match state with
        | Some s -> s
        | None -> failwith "No game state in context"

    let findDefinition (key: string) : CardDefinition =
        match Cards.all |> List.tryFind (fun definition -> definition.Key = key) with
        | Some definition -> definition
        | None -> failwith $"Unknown definition key: {key}"

    let cardName (card: Card) : string =
        match card.info with
        | CardInfo.Monster (name, _, _, _) -> name
        | CardInfo.Other name -> name

    let nameToKey (name: string) : string option =
        Cards.all
        |> List.tryFind (fun definition -> definition.Name = name)
        |> Option.map (fun definition -> definition.Key)

    [<Given>]
    member _.``a deck entry list with 4 Skull Servant cards and 36 other card definitions`` () =
        let skullServant = findDefinition "SkullServant"
        let others =
            Cards.all
            |> List.filter (fun definition -> definition.Key <> "SkullServant")
            |> List.take 18
            |> List.collect (fun definition -> List.init 2 (fun _ -> definition))

        StepHelpers.deckEntryList <- List.init 4 (fun _ -> skullServant) @ others

    [<Given>]
    member _.``a random deck built from the card pool with seed (.*)`` (seed) =
        let rng = System.Random(int seed)

        match Cards.buildRandom rng Cards.all with
        | Ok deck -> StepHelpers.randomDeckForTests <- deck
        | Error error -> failwith $"buildRandom failed: {error}"

    [<Given>]
    member _.``a built Skull Servant is in player 1 hand in Main Phase 1 with empty zone 0`` () =
        resetCardRegistry ()
        let deck, featuredCard = buildDeckFeaturing "SkullServant"

        let cardName =
            match featuredCard.info with
            | CardInfo.Monster (name, _, _, _) -> name
            | CardInfo.Other name -> name

        registerCard cardName featuredCard.id

        let opponentDeck = makeDeck "OpponentDeck" 5
        state <-
            Some (
                buildMainPhase1State
                    Player1
                    1
                    deck
                    [ featuredCard ]
                    opponentDeck
                    []
            )

    [<When>]
    member _.``Cards.build is called on the deck entry list`` () =
        buildResult <- Some (Cards.build StepHelpers.deckEntryList)

    [<When>]
    member _.``Cards.buildRandom is called with an empty card pool`` () =
        buildRandomResult <- Some (Cards.buildRandom (System.Random()) [])

    [<Then>]
    member _.``the card pool contains (.*) definitions`` (count) =
        Assert.Equal(int count, Cards.all.Length)

    [<Then>]
    member _.``card definition "(.*)" has level (.*) attack (.*) defense (.*)`` (key, level, attack, defense) =
        let definition = findDefinition key
        Assert.Equal(int level, definition.Level)
        Assert.Equal(int attack, definition.Attack)
        Assert.Equal(int defense, definition.Defense)

    [<Then>]
    member _.``build fails with wrong size (.*) expected (.*)`` (actual, expected) =
        match buildResult with
        | Some (Error (WrongSize (expectedSize, actualSize))) ->
            Assert.Equal(int expected, expectedSize)
            Assert.Equal(int actual, actualSize)
        | Some (Ok _) -> failwith "Expected build to fail with wrong size"
        | Some (Error other) -> failwith $"Expected WrongSize but got {other}"
        | None -> failwith "Cards.build was not called"

    [<Then>]
    member _.``build fails with too many copies of (.*)`` (key) =
        match buildResult with
        | Some (Error (TooManyCopies (definitionKey, count))) ->
            Assert.Equal(key, definitionKey)
            Assert.True(count > 3)
        | Some (Ok _) -> failwith "Expected build to fail with too many copies"
        | Some (Error other) -> failwith $"Expected TooManyCopies but got {other}"
        | None -> failwith "Cards.build was not called"

    [<Then>]
    member _.``buildRandom fails with EmptyCardPool`` () =
        match buildRandomResult with
        | Some (Error EmptyCardPool) -> ()
        | Some (Ok _) -> failwith "Expected buildRandom to fail with EmptyCardPool"
        | Some (Error other) -> failwith $"Expected EmptyCardPool but got {other}"
        | None -> failwith "Cards.buildRandom was not called"

    [<Then>]
    member _.``no definition key appears more than 3 times in the random deck`` () =
        let keys =
            StepHelpers.randomDeckForTests
            |> List.choose (cardName >> nameToKey)

        let tooMany =
            keys
            |> List.countBy id
            |> List.tryFind (fun (_, count) -> count > 3)

        match tooMany with
        | Some (key, count) -> failwith $"Definition key {key} appears {count} times"
        | None -> ()

    [<Then>]
    member _.``all cards in the random deck come from the card pool`` () =
        let poolNames =
            Cards.all
            |> List.map (fun definition -> definition.Name)
            |> Set.ofList

        let unknown =
            StepHelpers.randomDeckForTests
            |> List.map cardName
            |> List.filter (fun name -> not (Set.contains name poolNames))

        Assert.Empty(unknown)

    [<Then>]
    member _.``built Skull Servant can be normal summoned to zone (.*)`` (zoneIndex) =
        let current = requireState ()
        let card = findHandCardByName current current.ActivePlayer "Skull Servant"
        Assert.True(hasNormalSummonStarter current card.id)

        match apply current (NormalSummon card.id) with
        | Ok afterDeclare -> Assert.True(hasSelectZoneChoice afterDeclare (int zoneIndex))
        | Error e -> failwith $"Expected Ok from NormalSummon, got Error {e}"
