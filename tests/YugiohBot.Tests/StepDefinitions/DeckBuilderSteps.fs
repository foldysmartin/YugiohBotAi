namespace YugiohBot.Tests.StepDefinitions

open TickSpec
open global.Xunit
open YugiohBot.Catalog
open YugiohBot.DeckBuilder
open YugiohBot.Duel

type DeckBuilderSteps() =
    let mutable deckEntries: CatalogCard list = []
    let mutable validationResult: Result<unit, DeckError> option = None
    let mutable randomDeck: Card list = []
    let mutable unshuffledDeck: Card list = []
    let mutable shuffledDeck: Card list = []

    let findCatalogCard (key: string) : CatalogCard =
        match Catalog.all |> List.tryFind (fun card -> card.Key = key) with
        | Some card -> card
        | None -> failwith $"Unknown catalog key: {key}"

    let cardName (card: Card) : string =
        match card.info with
        | CardInfo.Monster (name, _, _, _) -> name
        | CardInfo.Other name -> name

    let nameToKey (name: string) : string option =
        Catalog.all
        |> List.tryFind (fun card -> card.Name = name)
        |> Option.map (fun card -> card.Key)

    [<Given>]
    member _.``a deck entry list with (.*) Skull Servant cards`` (count) =
        let skullServant = findCatalogCard "SkullServant"
        deckEntries <- List.init (int count) (fun _ -> skullServant)

    [<Given>]
    member _.``a deck entry list with 4 Skull Servant cards and 36 other catalog cards`` () =
        let skullServant = findCatalogCard "SkullServant"
        let others =
            Catalog.all
            |> List.filter (fun card -> card.Key <> "SkullServant")
            |> List.collect (fun card -> List.init 2 (fun _ -> card))

        deckEntries <- List.init 4 (fun _ -> skullServant) @ others

    [<Given>]
    member _.``a random deck built from the catalog with seed (.*)`` (seed) =
        let rng = System.Random(int seed)

        match DeckBuilder.buildRandom rng Catalog.all with
        | Ok deck -> randomDeck <- deck
        | Error error -> failwith $"buildRandom failed: {error}"

    [<Given>]
    member _.``an unshuffled deck of 40 distinct catalog cards with seed (.*)`` (_seed) =
        let pool =
            Catalog.all
            |> List.collect (fun card -> List.init 3 (fun _ -> card))

        unshuffledDeck <-
            pool
            |> List.take 40
            |> List.map Catalog.instantiate

    [<When>]
    member _.``validateEntries is called on the deck entry list`` () =
        validationResult <- Some (DeckBuilder.validateEntries deckEntries)

    [<When>]
    member _.``the deck is shuffled with seed (.*)`` (seed) =
        let rng = System.Random(int seed)
        shuffledDeck <- DeckBuilder.shuffle rng unshuffledDeck

    [<Then>]
    member _.``validation fails with wrong size (.*) expected (.*)`` (actual, expected) =
        match validationResult with
        | Some (Error (WrongSize (expectedSize, actualSize))) ->
            Assert.Equal(int expected, expectedSize)
            Assert.Equal(int actual, actualSize)
        | Some (Ok ()) -> failwith "Expected validation to fail with wrong size"
        | Some (Error other) -> failwith $"Expected WrongSize but got {other}"
        | None -> failwith "validateEntries was not called"

    [<Then>]
    member _.``validation fails with too many copies of (.*)`` (key) =
        match validationResult with
        | Some (Error (TooManyCopies (catalogKey, count))) ->
            Assert.Equal(key, catalogKey)
            Assert.True(count > 3)
        | Some (Ok ()) -> failwith "Expected validation to fail with too many copies"
        | Some (Error other) -> failwith $"Expected TooManyCopies but got {other}"
        | None -> failwith "validateEntries was not called"

    [<Then>]
    member _.``the random deck has (.*) cards`` (count) =
        Assert.Equal(int count, randomDeck.Length)

    [<Then>]
    member _.``no catalog key appears more than 3 times in the random deck`` () =
        let keys =
            randomDeck
            |> List.choose (cardName >> nameToKey)

        let tooMany =
            keys
            |> List.countBy id
            |> List.tryFind (fun (_, count) -> count > 3)

        match tooMany with
        | Some (key, count) -> failwith $"Catalog key {key} appears {count} times"
        | None -> ()

    [<Then>]
    member _.``all cards in the random deck come from the catalog pool`` () =
        let catalogNames =
            Catalog.all
            |> List.map (fun card -> card.Name)
            |> Set.ofList

        let unknown =
            randomDeck
            |> List.map cardName
            |> List.filter (fun name -> not (Set.contains name catalogNames))

        Assert.Empty(unknown)

    [<Then>]
    member _.``the shuffled deck order differs from the unshuffled`` () =
        Assert.Equal(unshuffledDeck.Length, shuffledDeck.Length)

        let orderDiffers =
            List.zip unshuffledDeck shuffledDeck
            |> List.exists (fun (left, right) -> left.id <> right.id)

        Assert.True(orderDiffers, "Shuffled deck order should differ from unshuffled")
