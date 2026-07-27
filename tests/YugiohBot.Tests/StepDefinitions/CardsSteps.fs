namespace YugiohBot.Tests.StepDefinitions

open TickSpec
open global.Xunit
open YugiohBot.Cards
open YugiohBot.Board
open YugiohBot.Duel
open StepHelpers

type CardsSteps() =
    let mutable buildResult: Result<Card list, DeckError> option = None
    let mutable buildRandomResult: Result<Card list, DeckError> option = None
    let mutable state: DuelState option = None
    let mutable instantiatedCard: Card option = None

    let requireState () =
        match state with
        | Some s -> s
        | None -> failwith "No game state in context"

    let findDefinition (key: string) : CardDefinition =
        match Cards.all |> List.tryFind (fun definition -> CardDefinition.key definition = key) with
        | Some definition -> definition
        | None -> failwith $"Unknown definition key: {key}"

    let cardName (card: Card) : string =
        match card.Data.info with
        | CardInfo.Monster (name, _, _, _, _, _) -> name
        | CardInfo.Spell (name, _) | CardInfo.Trap (name, _) -> name

    let nameToKey (name: string) : string option =
        Cards.all
        |> List.tryFind (fun definition -> CardDefinition.name definition = name)
        |> Option.map CardDefinition.key

    [<Given>]
    member _.``a deck entry list with 4 Skull Servant cards and 36 other card definitions`` () =
        let skullServant = findDefinition "SkullServant"
        let others =
            Cards.all
            |> List.filter (fun definition -> CardDefinition.key definition <> "SkullServant")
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
            match featuredCard.Data.info with
            | CardInfo.Monster (name, _, _, _, _, _) -> name
            | CardInfo.Spell (name, _) | CardInfo.Trap (name, _) -> name

        registerCard cardName featuredCard.Data.id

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

    [<When>]
    member _.``Blue Medicine is instantiated from the catalog`` () =
        instantiatedCard <- Some (Cards.instantiate (findDefinition "BlueMedicine"))

    [<When>]
    member _.``Mooyan Curry is instantiated from the catalog`` () =
        instantiatedCard <- Some (Cards.instantiate (findDefinition "MooyanCurry"))

    [<When>]
    member _.``Shield & Sword is instantiated from the catalog`` () =
        instantiatedCard <- Some (Cards.instantiate (findDefinition "ShieldAndSword"))

    [<When>]
    member _.``Machine Conversion Factory is instantiated from the catalog`` () =
        instantiatedCard <- Some (Cards.instantiate (findDefinition "MachineConversionFactory"))

    [<When>]
    member _.``Forest is instantiated from the catalog`` () =
        instantiatedCard <- Some (Cards.instantiate (findDefinition "Forest"))

    [<When>]
    member _.``Wasteland is instantiated from the catalog`` () =
        instantiatedCard <- Some (Cards.instantiate (findDefinition "Wasteland"))

    [<When>]
    member _.``Seven Colored Fish is instantiated from the catalog`` () =
        instantiatedCard <- Some (Cards.instantiate (findDefinition "SevenColoredFish"))

    [<When>]
    member _.``Dark Elf is instantiated from the catalog`` () =
        instantiatedCard <- Some (Cards.instantiate (findDefinition "DarkElf"))

    [<When>]
    member _.``Bladefly is instantiated from the catalog`` () =
        instantiatedCard <- Some (Cards.instantiate (findDefinition "Bladefly"))

    [<When>]
    member _.``Power of Kaishin is instantiated from the catalog`` () =
        instantiatedCard <- Some (Cards.instantiate (findDefinition "PowerOfKaishin"))

    [<When>]
    member _.``Raise Body Heat is instantiated from the catalog`` () =
        instantiatedCard <- Some (Cards.instantiate (findDefinition "RaiseBodyHeat"))

    [<When>]
    member _.``Silver Bow and Arrow is instantiated from the catalog`` () =
        instantiatedCard <- Some (Cards.instantiate (findDefinition "SilverBowAndArrow"))

    [<When>]
    member _.``Sword of Dark Destruction is instantiated from the catalog`` () =
        instantiatedCard <- Some (Cards.instantiate (findDefinition "SwordOfDarkDestruction"))

    [<When>]
    member _.``Cocoon of Evolution is instantiated from the catalog`` () =
        instantiatedCard <- Some (Cards.instantiate (findDefinition "CocoonOfEvolution"))

    [<When>]
    member _.``Larvae Moth is instantiated from the catalog`` () =
        instantiatedCard <- Some (Cards.instantiate (findDefinition "LarvaeMoth"))

    [<When>]
    member _.``Great Moth is instantiated from the catalog`` () =
        instantiatedCard <- Some (Cards.instantiate (findDefinition "GreatMoth"))

    [<When>]
    member _.``Perfectly Ultimate Great Moth is instantiated from the catalog`` () =
        instantiatedCard <- Some (Cards.instantiate (findDefinition "PerfectlyUltimateGreatMoth"))

    [<Then>]
    member _.``the card pool contains (.*) definitions`` (count) =
        Assert.Equal(int count, Cards.all.Length)

    [<Then>]
    member _.``card definition "(.*)" has level (.*) attack (.*) defense (.*)`` (key, level, attack, defense) =
        match findDefinition key with
        | CardDefinition.Monster monster ->
            Assert.Equal(int level, monster.Level)
            Assert.Equal(int attack, monster.Attack)
            Assert.Equal(int defense, monster.Defense)
        | CardDefinition.Spell _ | CardDefinition.Trap _ -> failwith $"Expected monster definition for key {key}"

    [<Then>]
    member _.``card definition "(.*)" has monster type (.*)`` (key, monsterTypeName) =
        match findDefinition key with
        | CardDefinition.Monster monster ->
            let expected =
                match monsterTypeName with
                | "Insect" -> Insect
                | "Beast" -> Beast
                | "Plant" -> Plant
                | "BeastWarrior" -> BeastWarrior
                | "Warrior" -> Warrior
                | "Zombie" -> Zombie
                | "Dragon" -> Dragon
                | "Dinosaur" -> Dinosaur
                | "Fish" -> Fish
                | "Machine" -> Machine
                | "Fiend" -> Fiend
                | "Rock" -> Rock
                | "Spellcaster" -> Spellcaster
                | "Aqua" -> Aqua
                | "Fairy" -> Fairy
                | other -> failwith $"Unknown monster type: {other}"

            Assert.Equal(expected, monster.MonsterType)
        | CardDefinition.Spell _ | CardDefinition.Trap _ -> failwith $"Expected monster definition for key {key}"

    [<Then>]
    member _.``card definition "(.*)" has attribute (.*)`` (key, attributeName) =
        match findDefinition key with
        | CardDefinition.Monster monster ->
            let expected =
                match attributeName with
                | "Dark" -> Dark
                | "Light" -> Light
                | "Earth" -> Earth
                | "Water" -> Water
                | "Fire" -> Fire
                | "Wind" -> Wind
                | other -> failwith $"Unknown attribute: {other}"

            Assert.Equal(expected, monster.Attribute)
        | CardDefinition.Spell _ | CardDefinition.Trap _ -> failwith $"Expected monster definition for key {key}"

    [<Then>]
    member _.``card definition "(.*)" is a normal spell named "(.*)"`` (key, expectedName) =
        match findDefinition key with
        | CardDefinition.Spell spell ->
            Assert.Equal(SpellType.Normal, spell.SpellType)
            Assert.Equal(expectedName, spell.Name)
        | CardDefinition.Monster _ | CardDefinition.Trap _ -> failwith $"Expected spell definition for key {key}"

    [<Then>]
    member _.``card definition "(.*)" is a field spell named "(.*)"`` (key, expectedName) =
        match findDefinition key with
        | CardDefinition.Spell spell ->
            Assert.Equal(SpellType.Field, spell.SpellType)
            Assert.Equal(expectedName, spell.Name)
        | CardDefinition.Monster _ | CardDefinition.Trap _ -> failwith $"Expected spell definition for key {key}"

    [<Then>]
    member _.``card definition "(.*)" is an equip spell named "(.*)"`` (key, expectedName) =
        match findDefinition key with
        | CardDefinition.Spell spell ->
            Assert.Equal(SpellType.Equip, spell.SpellType)
            Assert.Equal(expectedName, spell.Name)
        | CardDefinition.Monster _ | CardDefinition.Trap _ -> failwith $"Expected spell definition for key {key}"

    [<Then>]
    member _.``card definition "(.*)" is a normal trap named "(.*)"`` (key, expectedName) =
        match findDefinition key with
        | CardDefinition.Trap trap ->
            Assert.Equal(TrapType.Normal, trap.TrapType)
            Assert.Equal(expectedName, trap.Name)
        | CardDefinition.Monster _ | CardDefinition.Spell _ -> failwith $"Expected trap definition for key {key}"

    [<Then>]
    member _.``the instantiated card is a normal spell named "(.*)"`` (expectedName) =
        match instantiatedCard with
        | Some card ->
            match card.Data.info with
            | CardInfo.Spell (name, SpellType.Normal) -> Assert.Equal(expectedName, name)
            | _ -> failwith "Expected instantiated normal spell"
        | None -> failwith "No instantiated card in context"

    [<Then>]
    member _.``the instantiated card is a field spell named "(.*)"`` (expectedName) =
        match instantiatedCard with
        | Some card ->
            match card.Data.info with
            | CardInfo.Spell (name, SpellType.Field) -> Assert.Equal(expectedName, name)
            | _ -> failwith "Expected instantiated field spell"
        | None -> failwith "No instantiated card in context"

    [<Then>]
    member _.``the instantiated card is an equip spell named "(.*)"`` (expectedName) =
        match instantiatedCard with
        | Some card ->
            match card.Data.info with
            | CardInfo.Spell (name, SpellType.Equip) -> Assert.Equal(expectedName, name)
            | _ -> failwith "Expected instantiated equip spell"
        | None -> failwith "No instantiated card in context"

    [<Then>]
    member _.``the instantiated card is a monster named "(.*)" with type (.*) and attribute (.*)`` (expectedName, monsterTypeName, attributeName) =
        match instantiatedCard with
        | Some card ->
            match card.Data.info with
            | CardInfo.Monster (name, _, _, _, monsterType, attribute) ->
                Assert.Equal(expectedName, name)

                let expectedType =
                    match monsterTypeName with
                    | "Insect" -> Insect
                    | "Aqua" -> Aqua
                    | "Fairy" -> Fairy
                    | other -> failwith $"Unknown monster type: {other}"

                let expectedAttribute =
                    match attributeName with
                    | "Wind" -> Wind
                    | "Water" -> Water
                    | "Light" -> Light
                    | "Earth" -> Earth
                    | other -> failwith $"Unknown attribute: {other}"

                Assert.Equal(expectedType, monsterType)
                Assert.Equal(expectedAttribute, attribute)
            | _ -> failwith "Expected instantiated monster"
        | None -> failwith "No instantiated card in context"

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
            |> List.map CardDefinition.name
            |> Set.ofList

        let unknown =
            StepHelpers.randomDeckForTests
            |> List.map cardName
            |> List.filter (fun name -> not (Set.contains name poolNames))

        Assert.Empty(unknown)

    [<Then>]
    member _.``built Skull Servant can be normal summoned to zone (.*)`` (zoneIndex) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) "Skull Servant"
        Assert.True(hasNormalSummonStarter current card.Data.id)

        match Duel.apply current (NormalSummon card.Data.id) with
        | Ok afterDeclare -> Assert.True(hasSelectZoneChoice afterDeclare (int zoneIndex))
        | Error e -> failwith $"Expected Ok from NormalSummon, got Error {e}"
