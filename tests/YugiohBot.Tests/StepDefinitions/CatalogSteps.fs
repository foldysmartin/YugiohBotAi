namespace YugiohBot.Tests.StepDefinitions

open TickSpec
open global.Xunit
open YugiohBot.Catalog
open YugiohBot.Duel
open StepHelpers

type CatalogSteps() =
    let mutable state: GameState option = None

    let requireState () =
        match state with
        | Some s -> s
        | None -> failwith "No game state in context"

    let findCatalogCard (key: string) : CatalogCard =
        match Catalog.all |> List.tryFind (fun card -> card.Key = key) with
        | Some card -> card
        | None -> failwith $"Unknown catalog key: {key}"

    [<Given>]
    member _.``an instantiated Skull Servant is in player 1 hand in Main Phase 1 with empty zone 0`` () =
        resetCardRegistry ()
        let catalogCard = findCatalogCard "SkullServant"
        let card = Catalog.instantiate catalogCard
        registerCard catalogCard.Name card.id

        let deck = makeDeck "Deck" 5
        state <-
            Some (
                buildMainPhase1State
                    Player1
                    1
                    deck
                    [ card ]
                    (makeDeck "OpponentDeck" 5)
                    []
            )

    [<Then>]
    member _.``the catalog contains (.*) cards`` (count) =
        Assert.Equal(int count, Catalog.all.Length)

    [<Then>]
    member _.``catalog card "(.*)" has level (.*) attack (.*) defense (.*)`` (key, level, attack, defense) =
        let card = findCatalogCard key
        Assert.Equal(int level, card.Level)
        Assert.Equal(int attack, card.Attack)
        Assert.Equal(int defense, card.Defense)

    [<Then>]
    member _.``instantiated Skull Servant can be normal summoned to zone (.*)`` (zoneIndex) =
        let current = requireState ()
        let card = findHandCardByName current current.ActivePlayer "Skull Servant"
        Assert.True(hasNormalSummonAction current card (int zoneIndex))
