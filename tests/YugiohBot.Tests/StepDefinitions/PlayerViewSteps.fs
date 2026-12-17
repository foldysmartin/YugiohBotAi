namespace YugiohBot.Tests.StepDefinitions

open TickSpec
open global.Xunit
open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.PlayerView
open StepHelpers

/// Every CardData a PlayerState carries, wherever it sits; shared with the leak properties.
module internal PlayerViewCards =
    let private viewerMonsterCard =
        function
        | ViewerMonster.Set card -> card
        | ViewerMonster.FaceUp (card, _, _, _, _) -> card

    let private viewerSpellTrapCard =
        function
        | ViewerSpellTrap.Set (card, _) -> card
        | ViewerSpellTrap.FaceUp (card, _) -> card

    let private opponentMonsterCard =
        function
        | OpponentMonster.FaceDown -> None
        | OpponentMonster.Revealed card -> Some card
        | OpponentMonster.FaceUp (card, _, _, _, _) -> Some card

    let private opponentSpellTrapCard =
        function
        | OpponentSpellTrap.FaceDown _ -> None
        | OpponentSpellTrap.Revealed (card, _) -> Some card
        | OpponentSpellTrap.FaceUp (card, _) -> Some card

    let all (view: PlayerState) : CardData list =
        let own = view.ViewerZones
        let opponent = view.OpponentZones

        List.concat [
            own.Hand
            own.MonsterZones |> ZoneRow.choose (viewerMonsterCard >> Some)
            own.SpellTrapZones |> ZoneRow.choose (viewerSpellTrapCard >> Some)
            own.FieldZone |> Option.map viewerSpellTrapCard |> Option.toList
            own.Graveyard
            own.Deck.Contents
            own.Deck.LookingAt
            opponent.Hand.Visible
            opponent.MonsterZones |> ZoneRow.choose opponentMonsterCard
            opponent.SpellTrapZones |> ZoneRow.choose opponentSpellTrapCard
            opponent.FieldZone |> Option.bind opponentSpellTrapCard |> Option.toList
            opponent.Graveyard
        ]

module private PlayerViewStepHelpers =
    let parseFaceUpPosition (text: string) : Position =
        match text with
        | "face-up attack" -> FaceUpAttack
        | "face-up defense" -> FaceUpDefense
        | other -> failwith $"Unknown face-up position: {other}"

    let names (cards: CardData list) = cards |> List.map cardDataName

    let expectSameCards (expectedSpec: string) (actual: CardData list) =
        Assert.Equal<string list>(List.sort (parseQuotedCardNames expectedSpec), List.sort (names actual))

    /// Events print their card ids with %A, so this sees an id in any field of any case.
    let mentionsCard (cardId: CardId) (event: PlayerEvent) =
        (sprintf "%A" event).Contains(string cardId)

/// Steps that read PlayerView.project over the scenario state owned by GameSteps.
type PlayerViewSteps(game: GameSteps) =
    let mutable view: PlayerState option = None

    let requireView () =
        match view with
        | Some current -> current
        | None -> failwith "No player view in context"

    let opponentMonsterAt (zoneIndex: string) = (requireView ()).OpponentZones.MonsterZones |> zoneSlot (int zoneIndex)
    let opponentSpellTrapAt (zoneIndex: string) = (requireView ()).OpponentZones.SpellTrapZones |> zoneSlot (int zoneIndex)
    let viewerMonsterAt (zoneIndex: string) = (requireView ()).ViewerZones.MonsterZones |> zoneSlot (int zoneIndex)
    let viewerSpellTrapAt (zoneIndex: string) = (requireView ()).ViewerZones.SpellTrapZones |> zoneSlot (int zoneIndex)

    [<Given>]
    member _.``card "(.*)" is publicly revealed`` (name: string) =
        let current = game.CurrentState
        let card = (findCardByName current name).Data
        let reveal: Board.AdditionalVisibility = { card = card; scope = Public }

        game.CurrentState <-
            withUpdatedBoard
                current
                { current.Board with AdditionalVisibility = current.Board.AdditionalVisibility @ [ reveal ] }

    [<When>]
    member _.``player (.*) views the duel`` (playerName: string) =
        view <- Some (PlayerView.project (parsePlayer playerName) game.CurrentState)

    [<Then>]
    member _.``the viewer's hand is (.*)`` (expected: string) =
        Assert.Equal<string list>(parseQuotedCardNames expected, PlayerViewStepHelpers.names (requireView ()).ViewerZones.Hand)

    [<Then>]
    member _.``the opponent's hand shows (\d+) cards with none visible`` (count: int) =
        let hand = (requireView ()).OpponentZones.Hand
        Assert.Equal(count, hand.Count)
        Assert.Empty(hand.Visible)

    [<Then>]
    member _.``the opponent's hand shows (\d+) cards with (".*") visible`` (count: int, visible: string) =
        let hand = (requireView ()).OpponentZones.Hand
        Assert.Equal(count, hand.Count)
        PlayerViewStepHelpers.expectSameCards visible hand.Visible

    [<Then>]
    member _.``the opponent's monster zone (\d) is face-down`` (zoneIndex: string) =
        Assert.Equal(Some OpponentMonster.FaceDown, opponentMonsterAt zoneIndex)

    [<Then>]
    member _.``the opponent's monster zone (\d) is revealed as "(.*)"`` (zoneIndex: string, name: string) =
        match opponentMonsterAt zoneIndex with
        | Some (OpponentMonster.Revealed card) -> Assert.Equal(name, cardDataName card)
        | other -> failwith $"Expected revealed {name} in opponent monster zone {zoneIndex}, got {other}"

    [<Then>]
    member _.``the (viewer's|opponent's) monster zone (\d) shows "(.*)" (face-up \w+) with (\d+) attack, (\d+) defense and (\d+) modifications``
        (side: string, zoneIndex: string, name: string, position: string, attack: int, defense: int, modifications: int)
        =
        let shown =
            match side with
            | "viewer's" ->
                match viewerMonsterAt zoneIndex with
                | Some (ViewerMonster.FaceUp (card, shownPosition, shownAttack, shownDefense, shownModifications)) ->
                    Some (card, shownPosition, shownAttack, shownDefense, shownModifications)
                | _ -> None
            | _ ->
                match opponentMonsterAt zoneIndex with
                | Some (OpponentMonster.FaceUp (card, shownPosition, shownAttack, shownDefense, shownModifications)) ->
                    Some (card, shownPosition, shownAttack, shownDefense, shownModifications)
                | _ -> None

        match shown with
        | Some (card, shownPosition, shownAttack, shownDefense, shownModifications) ->
            Assert.Equal(name, cardDataName card)
            Assert.Equal(PlayerViewStepHelpers.parseFaceUpPosition position, shownPosition)
            Assert.Equal((attack, defense), (shownAttack, shownDefense))
            Assert.Equal(modifications, shownModifications.Length)
        | None -> failwith $"Expected face-up {name} in the {side} monster zone {zoneIndex}"

    [<Then>]
    member _.``the viewer's monster zone (\d) is set with "(.*)"`` (zoneIndex: string, name: string) =
        match viewerMonsterAt zoneIndex with
        | Some (ViewerMonster.Set card) -> Assert.Equal(name, cardDataName card)
        | other -> failwith $"Expected set {name} in viewer monster zone {zoneIndex}, got {other}"

    [<Then>]
    member _.``the viewer's spell trap zone (\d) is set with "(.*)"`` (zoneIndex: string, name: string) =
        match viewerSpellTrapAt zoneIndex with
        | Some (ViewerSpellTrap.Set (card, _)) -> Assert.Equal(name, cardDataName card)
        | other -> failwith $"Expected set {name} in viewer spell trap zone {zoneIndex}, got {other}"

    [<Then>]
    member _.``the viewer's spell trap zone (\d) is face-up with "(.*)"`` (zoneIndex: string, name: string) =
        match viewerSpellTrapAt zoneIndex with
        | Some (ViewerSpellTrap.FaceUp (card, _)) -> Assert.Equal(name, cardDataName card)
        | other -> failwith $"Expected face-up {name} in viewer spell trap zone {zoneIndex}, got {other}"

    [<Then>]
    member _.``the viewer's field zone is face-up with "(.*)"`` (name: string) =
        match (requireView ()).ViewerZones.FieldZone with
        | Some (ViewerSpellTrap.FaceUp (card, _)) -> Assert.Equal(name, cardDataName card)
        | other -> failwith $"Expected face-up {name} in viewer field zone, got {other}"

    [<Then>]
    member _.``the opponent's spell trap zone (\d) is face-down`` (zoneIndex: string) =
        match opponentSpellTrapAt zoneIndex with
        | Some (OpponentSpellTrap.FaceDown _) -> ()
        | other -> failwith $"Expected face-down card in opponent spell trap zone {zoneIndex}, got {other}"

    [<Then>]
    member _.``the opponent's spell trap zone (\d) is revealed as "(.*)"`` (zoneIndex: string, name: string) =
        match opponentSpellTrapAt zoneIndex with
        | Some (OpponentSpellTrap.Revealed (card, _)) -> Assert.Equal(name, cardDataName card)
        | other -> failwith $"Expected revealed {name} in opponent spell trap zone {zoneIndex}, got {other}"

    [<Then>]
    member _.``the opponent's spell trap zone (\d) is face-up with "(.*)"`` (zoneIndex: string, name: string) =
        match opponentSpellTrapAt zoneIndex with
        | Some (OpponentSpellTrap.FaceUp (card, _)) -> Assert.Equal(name, cardDataName card)
        | other -> failwith $"Expected face-up {name} in opponent spell trap zone {zoneIndex}, got {other}"

    [<Then>]
    member _.``the opponent's field zone is face-down`` () =
        match (requireView ()).OpponentZones.FieldZone with
        | Some (OpponentSpellTrap.FaceDown _) -> ()
        | other -> failwith $"Expected face-down opponent field zone, got {other}"

    [<Then>]
    member _.``the opponent's field zone is face-up with "(.*)"`` (name: string) =
        match (requireView ()).OpponentZones.FieldZone with
        | Some (OpponentSpellTrap.FaceUp (card, _)) -> Assert.Equal(name, cardDataName card)
        | other -> failwith $"Expected face-up {name} in opponent field zone, got {other}"

    [<Then>]
    member _.``the view holds no card data for "(.*)"`` (name: string) =
        let cardId = lookupCardId name
        Assert.DoesNotContain(cardId, PlayerViewCards.all (requireView ()) |> List.map (fun card -> card.id))

    [<Then>]
    member _.``the viewer's deck contents are (.*)`` (expected: string) =
        PlayerViewStepHelpers.expectSameCards expected (requireView ()).ViewerZones.Deck.Contents

    [<Then>]
    member _.``the viewer is looking at (.*)`` (expected: string) =
        Assert.Equal<string list>(parseQuotedCardNames expected, PlayerViewStepHelpers.names (requireView ()).ViewerZones.Deck.LookingAt)

    [<Then>]
    member _.``the opponent's deck count is (\d+)`` (count: int) =
        Assert.Equal(count, (requireView ()).OpponentZones.DeckCount)

    [<Then>]
    member _.``the view shows player (.*) as the winner`` (playerName: string) =
        match (requireView ()).GameOver with
        | Some (winner, _) -> Assert.Equal(parsePlayer playerName, winner)
        | None -> failwith "Expected the view to show a finished duel"

    [<Then>]
    member _.``the view shows normal summon (available|unavailable) for player (.*)`` (availability: string, playerName: string) =
        let available = PlayerPair.get (parsePlayer playerName) (requireView ()).NormalSummonAvailable
        let expected = (availability = "available")
        Assert.Equal(expected, available)

    [<Then>]
    member _.``the observed events include a deck look by player (.*) of (\d+) cards from "(.*)"``
        (playerName: string, count: int, sourceName: string)
        =
        let expected = PlayerEvent.LookedAtDeck (parsePlayer playerName, positive count, lookupCardId sourceName)
        Assert.Contains(expected, (requireView ()).EventHistory)

    [<Then>]
    member _.``the observed events include (\d+) cards placed on top of player (.*)'s deck`` (count: int, playerName: string) =
        let placed = PlayerEvent.PlacedOnDeckTop (parsePlayer playerName)
        Assert.Equal(count, (requireView ()).EventHistory |> List.filter ((=) placed) |> List.length)

    [<Then>]
    member _.``the observed events include a set by player (.*) in monster zone (\d)`` (playerName: string, zoneIndex: int) =
        let expected = PlayerEvent.Set (FieldZone.MonsterZone zoneIndex, parsePlayer playerName)
        Assert.Contains(expected, (requireView ()).EventHistory)

    [<Then>]
    member _.``no observed event mentions (.*)`` (names: string) =
        let history = (requireView ()).EventHistory

        for name in parseQuotedCardNames names do
            let cardId = lookupCardId name
            Assert.DoesNotContain(history, fun event -> PlayerViewStepHelpers.mentionsCard cardId event)

    [<Then>]
    member _.``the first observed event mentioning "(.*)" is its flip summon`` (name: string) =
        let cardId = lookupCardId name
        let firstMention = (requireView ()).EventHistory |> List.tryFind (PlayerViewStepHelpers.mentionsCard cardId)
        Assert.Equal(Some (PlayerEvent.FlipSummoned cardId), firstMention)

    [<Then>]
    member _.``the observed events include a special summon of "(.*)" by player (.*) in monster zone (\d)``
        (name: string, playerName: string, zoneIndex: int)
        =
        let isThatSummon =
            function
            | PlayerEvent.SpecialSummoned (cardId, zone, player, _) ->
                cardId = lookupCardId name && zone = FieldZone.MonsterZone zoneIndex && player = parsePlayer playerName
            | _ -> false

        Assert.Contains((requireView ()).EventHistory, isThatSummon)
