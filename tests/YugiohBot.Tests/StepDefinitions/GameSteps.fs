namespace YugiohBot.Tests.StepDefinitions

open TickSpec
open global.Xunit
open YugiohBot.Board
open YugiohBot.ValueObjects
open YugiohBot.Duel
open YugiohBot.CardEffects.Monster
open StepHelpers

type private FieldMonster = Board.FieldMonster
type private FieldSpellTrap = Board.FieldSpellTrap
type private PlayerZones = Board.PlayerZones

module private BigEyeGameStepHelpers =
    let requirePlayerState (state: DuelState option) (playerName: string) =
        let current =
            match state with
            | Some value -> value
            | None -> failwith "No game state in context"

        let player = parsePlayer playerName

        if (Duel.answeringPlayer current) <> player then
            failwith $"Expected active player {player}, got {(Duel.answeringPlayer current)}"

        current

type GameSteps() =
    let mutable player1Deck: Card list = []
    let mutable player2Deck: Card list = []
    let mutable state: DuelState option = None
    let mutable setupError: SetupError option = None
    let mutable applyError: DuelError option = None

    let requireState () =
        match state with
        | Some s -> s
        | None -> failwith "No game state in context"

    let setGameOver (winner: PlayerId) (current: DuelState) =
        let loser = opponentOf winner

        withUpdatedBoard
            current
            { current.Board with GameOver = Some (winner, DeckOut loser) }

    let attackerCardIdFromName (_current: DuelState) (name: string) : CardId =
        lookupCardId name

    let parseTributeNames (tributeSpec: string) : CardId list =
        if System.String.IsNullOrWhiteSpace tributeSpec then
            []
        else
            tributeSpec.Split(',')
            |> Array.map (fun s -> s.Trim().Trim('"'))
            |> Array.filter (fun s -> s.Length > 0)
            |> Array.map lookupCardId
            |> Array.toList

    let applyActionExpectOk (action: Action) =
        let current = requireState ()

        match Duel.apply current action with
        | Ok next ->
            state <- Some next
            applyError <- None
        | Error e -> failwith $"Expected Ok from {action}, got Error {e}"

    let applyActionExpectOkPassingWindows (action: Action) =
        let current = requireState ()

        match Duel.apply current action with
        | Ok next ->
            state <- Some (passThroughFastActionWindows next)
            applyError <- None
        | Error e -> failwith $"Expected Ok from {action}, got Error {e}"

    let applyActionExpectError (action: Action) =
        let current = requireState ()

        match Duel.apply current action with
        | Ok _ -> failwith $"Expected Error from {action}, got Ok"
        | Error e -> applyError <- Some e

    let eventUnionName (event: Event) =
        let case, _ = Microsoft.FSharp.Reflection.FSharpValue.GetUnionFields(event, typeof<Event>)
        case.Name

    let eventMatchesCase (caseName: string) (event: Event) =
        eventUnionName event = caseName

    let eventMatchesCaseForCard (caseName: string) (cardName: string) (event: Event) =
        let cardId = lookupCardId cardName

        match event with
        | Activated (id, _, _) when caseName = "Activated" -> id = cardId
        | Resolved id when caseName = "Resolved" -> id = cardId
        | Destroyed id when caseName = "Destroyed" -> id = cardId
        | Flipped id when caseName = "Flipped" -> id = cardId
        | Revealed id when caseName = "Revealed" -> id = cardId
        | Unrevealed id when caseName = "Unrevealed" -> id = cardId
        | ModificationApplied (id, _) when caseName = "ModificationApplied" -> id = cardId
        | _ -> false

    let historyIndicesMatching (history: Events) (predicate: Event -> bool) =
        history
        |> List.indexed
        |> List.choose (fun (index, event) -> if predicate event then Some index else None)

    let leftmostSpellTrapZoneIndex (choices: Action list) =
        choices
        |> List.choose (function
            | SelectTarget (Target.SpellTrapZone zoneIndex) -> Some zoneIndex
            | _ -> None)
        |> List.sort
        |> List.tryHead

    let rec completeLeftmostSpellTrapZoneSelection (gameState: DuelState) =
        match gameState.PendingResolution with
        | Some (CardInput (_, choices, _)) ->
            match leftmostSpellTrapZoneIndex choices with
            | Some zoneIndex ->
                match Duel.apply gameState (SelectTarget (Target.SpellTrapZone zoneIndex)) with
                | Ok next -> completeLeftmostSpellTrapZoneSelection next
                | Error e ->
                    failwith $"Expected Ok from SelectTarget spell/trap zone {zoneIndex}, got Error {e}"
            | None -> gameState
        | Some (FastActionWindow _)
        | None -> gameState

    let applyActivateFromHandCompletingZone (cardId: CardId) =
        let current = requireState ()

        match Duel.apply current (Activate cardId) with
        | Error e -> failwith $"Expected Ok from Activate, got Error {e}"
        | Ok afterActivate ->
            state <- Some (afterActivate |> completeLeftmostSpellTrapZoneSelection |> passThroughFastActionWindows)
            applyError <- None

    let applyActivateFromHandCompletingZoneWithoutResolving (cardId: CardId) =
        let current = requireState ()

        match Duel.apply current (Activate cardId) with
        | Error e -> failwith $"Expected Ok from Activate, got Error {e}"
        | Ok afterActivate ->
            state <- Some (completeLeftmostSpellTrapZoneSelection afterActivate)
            applyError <- None

    let applySummonChain (name: string) (zoneIndex: int) (tributeCardIds: CardId list) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name

        match Duel.apply current (NormalSummon card.Data.id) with
        | Error e -> failwith $"Expected Ok from NormalSummon, got Error {e}"
        | Ok afterDeclare ->
            let mutable currentState = afterDeclare

            for tributeId in tributeCardIds do
                match Duel.apply currentState (SelectTarget (Target.Card tributeId)) with
                | Error e -> failwith $"Expected Ok from SelectTarget tribute, got Error {e}"
                | Ok next -> currentState <- next

            match Duel.apply currentState (SelectTarget (Target.MonsterZone zoneIndex)) with
            | Ok next ->
                state <- Some (passThroughFastActionWindows next)
                applyError <- None
            | Error e -> failwith $"Expected Ok from SelectTarget monster zone {zoneIndex}, got Error {e}"

    let applySetChain (name: string) (zoneIndex: int) (tributeCardIds: CardId list) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name

        match Duel.apply current (Action.Set card.Data.id) with
        | Error e -> failwith $"Expected Ok from Set, got Error {e}"
        | Ok afterDeclare ->
            let mutable currentState = afterDeclare

            for tributeId in tributeCardIds do
                match Duel.apply currentState (SelectTarget (Target.Card tributeId)) with
                | Error e -> failwith $"Expected Ok from SelectTarget tribute, got Error {e}"
                | Ok next -> currentState <- next

            match Duel.apply currentState (SelectTarget (Target.MonsterZone zoneIndex)) with
            | Ok next ->
                state <- Some (passThroughFastActionWindows next)
                applyError <- None
            | Error e -> failwith $"Expected Ok from SelectTarget monster zone {zoneIndex}, got Error {e}"

    let applyDeclareAndSelectZone (declare: Action) (zoneIndex: int) =
        let current = requireState ()

        match Duel.apply current declare with
        | Error e -> failwith $"Expected Ok from {declare}, got Error {e}"
        | Ok afterDeclare ->
            match Duel.apply afterDeclare (SelectTarget (Target.MonsterZone zoneIndex)) with
            | Ok next ->
                state <- Some (passThroughFastActionWindows next)
                applyError <- None
            | Error e -> failwith $"Expected Ok from SelectTarget monster zone {zoneIndex}, got Error {e}"

    let applyDeclareAndSelectZoneWithoutResolving (declare: Action) (zoneIndex: int) =
        let current = requireState ()

        match Duel.apply current declare with
        | Error e -> failwith $"Expected Ok from {declare}, got Error {e}"
        | Ok afterDeclare ->
            match Duel.apply afterDeclare (SelectTarget (Target.MonsterZone zoneIndex)) with
            | Ok next ->
                state <- Some next
                applyError <- None
            | Error e -> failwith $"Expected Ok from SelectTarget monster zone {zoneIndex}, got Error {e}"

    /// The scenario's duel state, shared with step classes that take GameSteps in their constructor.
    member _.CurrentState
        with get () = requireState ()
        and set (value: DuelState) = state <- Some value

    [<Given>]
    [<When>]
    member _.``the active player has level (.*) monster "(.*)" in hand`` (level, name) =
        let current = requireState ()
        state <- Some (addLevelMonsterToHand current (Duel.answeringPlayer current) name (int level))

    [<Given>]
    member _.``player (.*) has a deck of (.*) cards`` (player, count) =
        let playerId = parsePlayer player

        let otherDeck =
            match playerId with
            | Player1 -> player2Deck
            | Player2 -> player1Deck

        // Full reset for isolation, then restore the other player's already-built deck bag.
        resetCardRegistry ()
        otherDeck |> List.iter rememberCard

        let prefix =
            match playerId with
            | Player1 -> "P1Card"
            | Player2 -> "P2Card"

        let deck = makeDeck prefix (int count)

        match playerId with
        | Player1 -> player1Deck <- deck
        | Player2 -> player2Deck <- deck

    [<Given>]
    member _.``player (.*) has an ordered deck of (.*) distinct catalog cards`` (player, count) =
        let playerId = parsePlayer player

        let otherDeck =
            match playerId with
            | Player1 -> player2Deck
            | Player2 -> player1Deck

        resetCardRegistry ()
        otherDeck |> List.iter rememberCard

        let deck = orderedCatalogDeck ()

        if deck.Length <> int count then
            failwith $"orderedCatalogDeck returned {deck.Length} cards, expected {count}"

        match playerId with
        | Player1 -> player1Deck <- deck
        | Player2 -> player2Deck <- deck

    [<When>]
    member _.``a game is created with player (.*) going first`` (player) =
        match Duel.createGame testRng (parsePlayer player) player1Deck player2Deck with
        | Ok gameState ->
            state <- Some gameState
            setupError <- None
        | Error e ->
            state <- None
            setupError <- Some e

    [<Given>]
    member _.``the game ended with player (.*) winning`` (player) =
        resetCardRegistry ()
        state <- Some (buildGameOverState (parsePlayer player))

    [<Given>]
    member _.``the game is over with player (.*) winning`` (player) =
        state <- Some (setGameOver (parsePlayer player) (requireState ()))
        applyError <- None

    [<When>]
    member _.``the game becomes over with player (.*) winning`` (player) =
        state <- Some (setGameOver (parsePlayer player) (requireState ()))
        applyError <- None

    [<When>]
    member _.``the game is in Battle Phase on turn (.*)`` (turnNumber) =
        state <- Some (setBattlePhase (int turnNumber) (requireState ()))
        applyError <- None

    [<Given>]
    [<When>]
    member _.``the active player has monster "(.*)" in hand`` (name) =
        let current = requireState ()
        state <- Some (addMonsterToHand current (Duel.answeringPlayer current) name)

    [<Given>]
    [<When>]
    member _.``the active player has non-monster "(.*)" in hand`` (name) =
        let current = requireState ()
        state <- Some (addNonMonsterToHand current (Duel.answeringPlayer current) name)

    [<Given>]
    [<When>]
    member _.``the active player has only monsters "(.*)" and "(.*)" in hand`` (name1, name2) =
        let current = requireState ()
        state <- Some (setActivePlayerHandMonsters current [ name1; name2 ])

    [<Given>]
    [<When>]
    [<Then>]
    member _.``zone (.*) is empty`` (zoneIndex) =
        let current = requireState ()
        let player = (Duel.answeringPlayer current)

        match monsterZoneAt current player (int zoneIndex) with
        | None -> ()
        | Some _ -> failwith $"Expected zone {zoneIndex} to be empty"

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up attack monster "(.*)"`` (zoneIndex, name) =
        let current = requireState ()

        state <-
            Some(
                placeFaceUpAttack
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    name
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-down defense monster "(.*)"`` (zoneIndex, name) =
        let current = requireState ()

        state <-
            Some(
                placeFaceDownMonster
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    name
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-down defense monster "(.*)" with position changed this turn`` (zoneIndex, name) =
        let current = requireState ()

        state <-
            Some(
                placeMonsterInZoneWithStatsAndFlags
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceDownDefense
                    name
                    100
                    100
                    (Positive.value current.Board.TurnNumber - 1)
                    (Some (Positive.value current.Board.TurnNumber))
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up defense monster "(.*)"`` (zoneIndex, name) =
        let current = requireState ()

        state <-
            Some(
                placeMonsterInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpDefense
                    name
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``player (.*) zone (.*) already has a face-up attack monster "(.*)" with (.*) atk and (.*) def`` (playerName, zoneIndex, name, atk, def) =
        let current = requireState ()
        let player = parsePlayer playerName

        state <-
            Some(
                placeMonsterInZoneWithStats
                    current
                    player
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up attack monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up attack monster "(.*)" with (.*) atk and (.*) def and attack modifier (.*)`` (zoneIndex, name, atk, def, attackModifier) =
        let current = requireState ()

        state <-
            Some(
                placeMonsterWithModifiers
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    (int attackModifier)
                    0
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up attack monster "(.*)" with (.*) atk and (.*) def and attack modifier (.*) and defense modifier (.*)`` (zoneIndex, name, atk, def, attackModifier, defenseModifier) =
        let current = requireState ()

        state <-
            Some(
                placeMonsterWithModifiers
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    (int attackModifier)
                    (int defenseModifier)
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up Machine monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeTypedMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    6
                    Machine
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up Machine monster "(.*)" with (.*) atk and (.*) def and attack modifier (.*) and defense modifier (.*)`` (zoneIndex, name, atk, def, attackModifier, defenseModifier) =
        let current = requireState ()
        let card = monsterCardWithType name (int atk) (int def) 6 Machine
        registerCard name card.Data.id

        let fieldMonster: FieldMonster = {
            Card = card.Data
            Position = FaceUpAttack
            SummonedOnTurn = Positive.value current.Board.TurnNumber - 1
            PositionChangedOnTurn = None
            AttackedOnTurn = None
            Modifications = modificationsFromShorthand (int attackModifier) (int defenseModifier)
        }

        let zones = PlayerPair.get (Duel.answeringPlayer current) current.Board.Zones

        let updatedMonsterZones =
            zones.MonsterZones
            |> withZoneSlot (int zoneIndex) (Some fieldMonster)

        rememberCard card
        state <-
            Some (
                withUpdatedZones current { zones with MonsterZones = updatedMonsterZones } (Duel.answeringPlayer current)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up Aqua monster "(.*)" with (.*) atk and (.*) def and attack modifier (.*) and defense modifier (.*)`` (zoneIndex, name, atk, def, attackModifier, defenseModifier) =
        let current = requireState ()
        let card = monsterCardWithType name (int atk) (int def) 4 Aqua
        registerCard name card.Data.id

        let fieldMonster: FieldMonster = {
            Card = card.Data
            Position = FaceUpAttack
            SummonedOnTurn = Positive.value current.Board.TurnNumber - 1
            PositionChangedOnTurn = None
            AttackedOnTurn = None
            Modifications = modificationsFromShorthand (int attackModifier) (int defenseModifier)
        }

        let zones = PlayerPair.get (Duel.answeringPlayer current) current.Board.Zones

        let updatedMonsterZones =
            zones.MonsterZones
            |> withZoneSlot (int zoneIndex) (Some fieldMonster)

        rememberCard card
        state <-
            Some (
                withUpdatedZones current { zones with MonsterZones = updatedMonsterZones } (Duel.answeringPlayer current)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up Dinosaur monster "(.*)" with (.*) atk and (.*) def and attack modifier (.*) and defense modifier (.*)`` (zoneIndex, name, atk, def, attackModifier, defenseModifier) =
        let current = requireState ()
        let card = monsterCardWithType name (int atk) (int def) 6 Dinosaur
        registerCard name card.Data.id

        let fieldMonster: FieldMonster = {
            Card = card.Data
            Position = FaceUpAttack
            SummonedOnTurn = Positive.value current.Board.TurnNumber - 1
            PositionChangedOnTurn = None
            AttackedOnTurn = None
            Modifications = modificationsFromShorthand (int attackModifier) (int defenseModifier)
        }

        let zones = PlayerPair.get (Duel.answeringPlayer current) current.Board.Zones

        let updatedMonsterZones =
            zones.MonsterZones
            |> withZoneSlot (int zoneIndex) (Some fieldMonster)

        rememberCard card
        state <-
            Some (
                withUpdatedZones current { zones with MonsterZones = updatedMonsterZones } (Duel.answeringPlayer current)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up Fairy monster "(.*)" with (.*) atk and (.*) def and attack modifier (.*) and defense modifier (.*)`` (zoneIndex, name, atk, def, attackModifier, defenseModifier) =
        let current = requireState ()
        let card = monsterCardWithType name (int atk) (int def) 5 Fairy
        registerCard name card.Data.id

        let fieldMonster: FieldMonster = {
            Card = card.Data
            Position = FaceUpAttack
            SummonedOnTurn = Positive.value current.Board.TurnNumber - 1
            PositionChangedOnTurn = None
            AttackedOnTurn = None
            Modifications = modificationsFromShorthand (int attackModifier) (int defenseModifier)
        }

        let zones = PlayerPair.get (Duel.answeringPlayer current) current.Board.Zones

        let updatedMonsterZones =
            zones.MonsterZones
            |> withZoneSlot (int zoneIndex) (Some fieldMonster)

        rememberCard card
        state <-
            Some (
                withUpdatedZones current { zones with MonsterZones = updatedMonsterZones } (Duel.answeringPlayer current)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up Dark monster "(.*)" with (.*) atk and (.*) def and attack modifier (.*) and defense modifier (.*)`` (zoneIndex, name, atk, def, attackModifier, defenseModifier) =
        let current = requireState ()
        let card = monsterCardWithTypeAndAttribute name (int atk) (int def) 4 Warrior Dark
        registerCard name card.Data.id

        let fieldMonster: FieldMonster = {
            Card = card.Data
            Position = FaceUpAttack
            SummonedOnTurn = Positive.value current.Board.TurnNumber - 1
            PositionChangedOnTurn = None
            AttackedOnTurn = None
            Modifications = modificationsFromShorthand (int attackModifier) (int defenseModifier)
        }

        let zones = PlayerPair.get (Duel.answeringPlayer current) current.Board.Zones

        let updatedMonsterZones =
            zones.MonsterZones
            |> withZoneSlot (int zoneIndex) (Some fieldMonster)

        rememberCard card
        state <-
            Some (
                withUpdatedZones current { zones with MonsterZones = updatedMonsterZones } (Duel.answeringPlayer current)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-up Machine monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        state <-
            Some(
                placeTypedMonsterInZoneWithStats
                    current
                    opponent
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    6
                    Machine
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up Aqua monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeTypedMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    4
                    Aqua
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-up Aqua monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        state <-
            Some(
                placeTypedMonsterInZoneWithStats
                    current
                    opponent
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    4
                    Aqua
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up Fairy monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeTypedMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    5
                    Fairy
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-up Fairy monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        state <-
            Some(
                placeTypedMonsterInZoneWithStats
                    current
                    opponent
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    5
                    Fairy
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up Dinosaur monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeTypedMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    6
                    Dinosaur
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-up Dinosaur monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        state <-
            Some(
                placeTypedMonsterInZoneWithStats
                    current
                    opponent
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    6
                    Dinosaur
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up Dark monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeTypedMonsterInZoneWithStatsAndAttribute
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    4
                    Warrior
                    Dark
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-up Dark monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        state <-
            Some(
                placeTypedMonsterInZoneWithStatsAndAttribute
                    current
                    opponent
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    4
                    Warrior
                    Dark
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``player (.*) field zone has face-up equip "(.*)" equipped to "(.*)"`` (playerName, equipName, monsterName) =
        let current = requireState ()
        let player = parsePlayer playerName

        state <-
            Some(
                placeFaceUpEquipInFieldZoneEquippedTo
                    current
                    player
                    equipName
                    monsterName
            )

    [<Given>]
    [<When>]
    member _.``player (.*) spell trap zone (.*) has face-up "(.*)" equipped to "(.*)" activated on turn (.*)``
        (playerName, zoneIndex, equipName, monsterName, activatedTurn)
        =
        let current = requireState ()
        let player = parsePlayer playerName

        state <-
            Some(
                placeFaceUpSpellTrapEquippedTo
                    current
                    player
                    (int zoneIndex)
                    equipName
                    monsterName
                    (Some (int activatedTurn))
            )

    [<Given>]
    [<When>]
    member _.``player (.*) spell trap zone (.*) has face-up "(.*)" equipped to "(.*)" with no ActivatedOnTurn``
        (playerName, zoneIndex, equipName, monsterName)
        =
        let current = requireState ()
        let player = parsePlayer playerName

        state <-
            Some(
                placeFaceUpSpellTrapEquippedTo
                    current
                    player
                    (int zoneIndex)
                    equipName
                    monsterName
                    None
            )

    [<Then>]
    member _.``"(.*)" is matched by hasEquip turnsSinceActivatedAtLeast (.*)`` (monsterName, minimum) =
        Assert.True(
            monsterMatchedByFilter
                (requireState ())
                monsterName
                (cocoonHasEquipTurnsSinceActivatedAtLeast (int minimum))
        )

    [<Then>]
    member _.``"(.*)" is not matched by hasEquip turnsSinceActivatedAtLeast (.*)`` (monsterName, minimum) =
        Assert.False(
            monsterMatchedByFilter
                (requireState ())
                monsterName
                (cocoonHasEquipTurnsSinceActivatedAtLeast (int minimum))
        )

    [<Then>]
    member _.``"(.*)" is matched by hasEquip anyOf equips named "(.*)" or "(.*)"`` (monsterName, firstName, secondName) =
        Assert.True(
            monsterMatchedByFilter (requireState ()) monsterName (hasEquipNamedAnyOf firstName secondName)
        )

    [<Then>]
    member _.``"(.*)" is not matched by hasEquip anyOf equips named "(.*)" or "(.*)"``
        (monsterName, firstName, secondName)
        =
        Assert.False(
            monsterMatchedByFilter (requireState ()) monsterName (hasEquipNamedAnyOf firstName secondName)
        )

    [<When>]
    member _.``the active player equips to "(.*)" allowing for fastActions`` (monsterName) =
        let monsterCardId = lookupCardId monsterName
        applyActionExpectOk (SelectTarget (Target.Card monsterCardId))

    [<When>]
    member _.``the active player equips to "(.*)"`` (monsterName) =
        let monsterCardId = lookupCardId monsterName
        applyActionExpectOkPassingWindows (SelectTarget (Target.Card monsterCardId))

    [<Then>]
    member _.``"(.*)" is equipped to "(.*)"`` (equipName, monsterName) =
        Assert.True(isEquippedTo (requireState ()) equipName monsterName)

    [<Then>]
    member _.``"(.*)" ActivatedOnTurn is (.*)`` (cardName: string, expectedTurnText: string) =
        let current = requireState ()
        let actual = activatedOnTurnOf current cardName

        match expectedTurnText.Trim().ToLowerInvariant() with
        | "none" ->
            match actual with
            | None -> ()
            | Some turn -> failwith $"Expected ActivatedOnTurn None for {cardName}, got Some {turn}"
        | turnText ->
            match actual with
            | Some turn when turn = int turnText -> ()
            | other -> failwith $"Expected ActivatedOnTurn {turnText} for {cardName}, got {other}"

    [<Then>]
    member _.``"(.*)" SetOnTurn is (.*)`` (cardName: string, expectedTurnText: string) =
        let current = requireState ()
        let actual = setOnTurnOf current cardName

        match expectedTurnText.Trim().ToLowerInvariant() with
        | "none" ->
            match actual with
            | None -> ()
            | Some turn -> failwith $"Expected SetOnTurn None for {cardName}, got Some {turn}"
        | turnText ->
            match actual with
            | Some turn when turn = int turnText -> ()
            | other -> failwith $"Expected SetOnTurn {turnText} for {cardName}, got {other}"

    [<Then>]
    member _.``pending equip target selection is required`` () =
        Assert.True(pendingResolutionHasChoices (requireState ()))

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up attack beast monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeBeastMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up attack zombie monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeTypedMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    1
                    Zombie
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-down defense beast monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeBeastMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceDownDefense
                    name
                    (int atk)
                    (int def)
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-up attack insect monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        state <-
            Some(
                placeTypedMonsterInZoneWithStats
                    current
                    opponent
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    1
                    Insect
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up attack wind insect monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeWindInsectMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-up attack wind insect monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        state <-
            Some(
                placeWindInsectMonsterInZoneWithStats
                    current
                    opponent
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-down defense wind insect monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeWindInsectMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceDownDefense
                    name
                    (int atk)
                    (int def)
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up attack earth monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeEarthMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    4
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-up attack earth monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        state <-
            Some(
                placeEarthMonsterInZoneWithStats
                    current
                    opponent
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    4
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-down defense earth monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeEarthMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceDownDefense
                    name
                    (int atk)
                    (int def)
                    4
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up attack fish monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeTypedMonsterInZoneWithStatsAndAttribute
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    4
                    Fish
                    Water
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-up attack fish monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        state <-
            Some(
                placeTypedMonsterInZoneWithStatsAndAttribute
                    current
                    opponent
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    4
                    Fish
                    Water
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up attack bladefly monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, _atk, _def) =
        let current = requireState ()

        state <-
            Some(
                placeBladeflyMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-up attack bladefly monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, _atk, _def) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        state <-
            Some(
                placeBladeflyMonsterInZoneWithStats
                    current
                    opponent
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-down defense bladefly monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, _atk, _def) =
        let current = requireState ()

        state <-
            Some(
                placeBladeflyMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceDownDefense
                    name
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-down defense bladefly monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, _atk, _def) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        state <-
            Some(
                placeBladeflyMonsterInZoneWithStats
                    current
                    opponent
                    (int zoneIndex)
                    FaceDownDefense
                    name
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``the active player has bladefly monster "(.*)" with (.*) atk and (.*) def in hand`` (name, _attack, _defense) =
        let current = requireState ()
        state <- Some (addBladeflyToHand current (Duel.answeringPlayer current) name)

    [<Given>]
    [<When>]
    member _.``the active player has Cocoon of Evolution monster "(.*)" in hand`` (name) =
        let current = requireState ()
        state <- Some (addCocoonOfEvolutionToHand current (Duel.answeringPlayer current) name)

    [<Given>]
    [<When>]
    member _.``the active player has catalog monster "(.*)" in hand`` (name) =
        let current = requireState ()
        state <- Some (addCatalogMonsterToHand current (Duel.answeringPlayer current) name)

    [<Given>]
    [<When>]
    member _.``the active player has wind insect monster "(.*)" with (.*) atk and (.*) def in hand`` (name, attack, defense) =
        let current = requireState ()
        state <- Some (addWindInsectMonsterToHand current (Duel.answeringPlayer current) name (int attack) (int defense))

    [<Given>]
    [<When>]
    member _.``the active player has earth monster "(.*)" with (.*) atk and (.*) def in hand`` (name, attack, defense) =
        let current = requireState ()
        state <- Some (addEarthMonsterToHand current (Duel.answeringPlayer current) name (int attack) (int defense) 4)

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-up attack monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        state <-
            Some(
                placeMonsterInZoneWithStats
                    current
                    opponent
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-up defense monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        state <-
            Some(
                placeMonsterInZoneWithStats
                    current
                    opponent
                    (int zoneIndex)
                    FaceUpDefense
                    name
                    (int atk)
                    (int def)
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-down defense monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceDownDefense
                    name
                    (int atk)
                    (int def)
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-down defense monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        state <-
            Some(
                placeMonsterInZoneWithStats
                    current
                    opponent
                    (int zoneIndex)
                    FaceDownDefense
                    name
                    (int atk)
                    (int def)
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``player (.*) life points are (.*)`` (player, lifePoints) =
        let current = requireState ()
        let playerId = parsePlayer player

        state <-
            Some(
                withUpdatedBoard
                    current
                    { current.Board with
                        LifePoints = PlayerPair.set playerId (int lifePoints) current.Board.LifePoints }
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up defense monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpDefense
                    name
                    (int atk)
                    (int def)
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<When>]
    member _.``the active player attacks with "(.*)" targeting opponent "(.*)"`` (attackerName, defenderName) =
        let current = requireState ()
        let attackerCardId = attackerCardIdFromName current attackerName
        let defenderCardId = lookupCardId defenderName

        match Duel.apply current (Attack (attackerCardId, AttackTarget.Monster defenderCardId)) with
        | Ok next ->
            state <- Some (passThroughFastActionWindows next)
            applyError <- None
        | Error e -> failwith $"Expected Ok from Attack, got Error {e}"

    [<When>]
    member _.``the active player attacks with "(.*)" targeting opponent "(.*)" allowing for fastActions``
        (attackerName, defenderName)
        =
        let current = requireState ()
        let attackerCardId = attackerCardIdFromName current attackerName
        let defenderCardId = lookupCardId defenderName

        match Duel.apply current (Attack (attackerCardId, AttackTarget.Monster defenderCardId)) with
        | Ok next ->
            state <- Some next
            applyError <- None
        | Error e -> failwith $"Expected Ok from Attack, got Error {e}"

    [<When>]
    member _.``the active player attacks with "(.*)" directly`` (attackerName) =
        let current = requireState ()
        let attackerCardId = attackerCardIdFromName current attackerName

        match Duel.apply current (Attack (attackerCardId, Direct)) with
        | Ok next ->
            state <- Some (passThroughFastActionWindows next)
            applyError <- None
        | Error e -> failwith $"Expected Ok from Direct Attack, got Error {e}"

    [<When>]
    member _.``the active player attempts to attack with "(.*)" targeting opponent "(.*)"`` (attackerName, defenderName) =
        let current = requireState ()
        let attackerCardId = attackerCardIdFromName current attackerName
        let defenderCardId = lookupCardId defenderName

        match Duel.apply current (Attack (attackerCardId, AttackTarget.Monster defenderCardId)) with
        | Ok _ -> failwith "Expected Error from Attack, got Ok"
        | Error e -> applyError <- Some e

    [<When>]
    member _.``the active player attempts to attack with "(.*)" directly`` (attackerName) =
        let current = requireState ()
        let attackerCardId = attackerCardIdFromName current attackerName

        match Duel.apply current (Attack (attackerCardId, Direct)) with
        | Ok _ -> failwith "Expected Error from Direct Attack, got Ok"
        | Error e -> applyError <- Some e

    [<When>]
    member _.``the active player attempts to attack with "(.*)" targeting own "(.*)"`` (attackerName, ownMonsterName) =
        let current = requireState ()
        let attackerCardId = attackerCardIdFromName current attackerName
        let ownCardId = lookupCardId ownMonsterName

        match Duel.apply current (Attack (attackerCardId, AttackTarget.Monster ownCardId)) with
        | Ok _ -> failwith "Expected Error from Attack, got Ok"
        | Error e -> applyError <- Some e

    [<When>]
    member _.``the active player attempts to attack from zone (.*)`` (zoneIndex) =
        let current = requireState ()

        match Duel.apply current (attackFromZone current (int zoneIndex) Direct) with
        | Ok _ -> failwith "Expected Error from Attack, got Ok"
        | Error e -> applyError <- Some e

    [<When>]
    member _.``the active player attempts to attack from invalid zone (.*)`` (zoneIndex) =
        let current = requireState ()

        match Duel.apply current (attackFromZone current (int zoneIndex) Direct) with
        | Ok _ -> failwith "Expected Error from Attack, got Ok"
        | Error e -> applyError <- Some e

    [<When>]
    member _.``the active player flips monster in zone (\d+)`` (zoneIndex) =
        let current = requireState ()

        match Duel.apply current (flipSummonForZone current (int zoneIndex)) with
        | Ok next ->
            state <- Some (passThroughFastActionWindows next)
            applyError <- None
        | Error e -> failwith $"Expected Ok from FlipSummon, got Error {e}"

    [<When>]
    member _.``the active player flips monster in zone (\d+) allowing for fastActions`` (zoneIndex) =
        let current = requireState ()

        match Duel.apply current (flipSummonForZone current (int zoneIndex)) with
        | Ok next ->
            state <- Some next
            applyError <- None
        | Error e -> failwith $"Expected Ok from FlipSummon, got Error {e}"

    [<When>]
    member _.``the active player attempts to flip monster in zone (.*)`` (zoneIndex) =
        let current = requireState ()

        match Duel.apply current (flipSummonForZone current (int zoneIndex)) with
        | Ok _ -> failwith "Expected Error from FlipSummon, got Ok"
        | Error e -> applyError <- Some e

    [<When>]
    member _.``the active player attempts to flip monster in invalid zone (.*)`` (zoneIndex) =
        let current = requireState ()

        match Duel.apply current (flipSummonForZone current (int zoneIndex)) with
        | Ok _ -> failwith "Expected Error from FlipSummon, got Ok"
        | Error e -> applyError <- Some e

    [<When>]
    member _.``the active player changes position of monster in zone (\d+)`` (zoneIndex) =
        let current = requireState ()

        match Duel.apply current (changePositionForZone current (int zoneIndex)) with
        | Ok next ->
            state <- Some (passThroughFastActionWindows next)
            applyError <- None
        | Error e -> failwith $"Expected Ok from ChangePosition, got Error {e}"

    [<When>]
    member _.``the active player changes position of monster in zone (\d+) allowing for fastActions`` (zoneIndex) =
        let current = requireState ()

        match Duel.apply current (changePositionForZone current (int zoneIndex)) with
        | Ok next ->
            state <- Some next
            applyError <- None
        | Error e -> failwith $"Expected Ok from ChangePosition, got Error {e}"

    [<When>]
    member _.``the active player attempts to change position of monster in zone (.*)`` (zoneIndex) =
        let current = requireState ()

        match Duel.apply current (changePositionForZone current (int zoneIndex)) with
        | Ok _ -> failwith "Expected Error from ChangePosition, got Ok"
        | Error e -> applyError <- Some e

    [<When>]
    member _.``the active player normal summons "(.*)"`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        applyActionExpectOkPassingWindows (NormalSummon card.Data.id)

    [<When>]
    member _.``the active player sets "(.*)"`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        applyActionExpectOkPassingWindows (Action.Set card.Data.id)

    [<When>]
    member _.``the active player tributes "(.*)"`` (name) =
        applyActionExpectOkPassingWindows (SelectTarget (Target.Card (lookupCardId name)))

    [<When>]
    member _.``the active player selects zone (.*)`` (zoneIndex) =
        applyActionExpectOkPassingWindows (SelectTarget (Target.MonsterZone (int zoneIndex)))

    [<When>]
    member _.``the active player attempts to tribute "(.*)"`` (name) =
        applyActionExpectError (SelectTarget (Target.Card (lookupCardId name)))

    [<When>]
    member _.``the active player attempts to select zone (.*)`` (zoneIndex) =
        applyActionExpectError (SelectTarget (Target.MonsterZone (int zoneIndex)))

    [<When>]
    member _.``the active player attempts to set "(.*)"`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        applyActionExpectError (Action.Set card.Data.id)

    [<When>]
    member _.``the active player normal summons "(.*)" to zone (\d+)`` (name, zoneIndex) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        applyDeclareAndSelectZone (NormalSummon card.Data.id) (int zoneIndex)

    [<When>]
    member _.``the active player normal summons "(.*)" to zone (\d+) allowing for fastActions`` (name, zoneIndex) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        applyDeclareAndSelectZoneWithoutResolving (NormalSummon card.Data.id) (int zoneIndex)

    [<When>]
    member _.``the active player sets "(.*)" to zone (\d+)`` (name, zoneIndex) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        applyDeclareAndSelectZone (Action.Set card.Data.id) (int zoneIndex)

    [<When>]
    member _.``the active player sets "(.*)" to zone (\d+) allowing for fastActions`` (name, zoneIndex) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        applyDeclareAndSelectZoneWithoutResolving (Action.Set card.Data.id) (int zoneIndex)

    [<When>]
    member _.``the active player attempts to normal summon "(.*)"`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        applyActionExpectError (NormalSummon card.Data.id)

    [<When>]
    member _.``the active player attempts to normal summon "(.*)" to zone (.*)`` (name, _zoneIndex) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        applyActionExpectError (NormalSummon card.Data.id)

    [<When>]
    member _.``the active player attempts to set "(.*)" to zone (.*)`` (name, _zoneIndex) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        applyActionExpectError (Action.Set card.Data.id)

    [<When>]
    member _.``the active player attempts to normal summon with an unknown card`` () =
        applyActionExpectError (NormalSummon (System.Guid.NewGuid()))

    [<When>]
    member _.``the active player attempts to normal summon with an unknown card to zone (.*)`` (_zoneIndex) =
        applyActionExpectError (NormalSummon (System.Guid.NewGuid()))

    [<When>]
    member _.``the active player attempts to normal summon non-monster "(.*)" to zone (.*)`` (name, _zoneIndex) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        applyActionExpectError (NormalSummon card.Data.id)

    [<When>]
    member _.``the active player attempts to normal summon "(.*)" to invalid zone (.*)`` (name, zoneIndex) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name

        match Duel.apply current (NormalSummon card.Data.id) with
        | Error e -> applyError <- Some e
        | Ok afterDeclare ->
            match Duel.apply afterDeclare (SelectTarget (Target.MonsterZone (int zoneIndex))) with
            | Ok _ -> failwith "Expected Error from SelectTarget monster zone, got Ok"
            | Error e -> applyError <- Some e

    [<When>]
    member _.``the active player tribute summons "(.*)" to zone (.*) tributing "(.*)"`` (name, zoneIndex, tributeNames) =
        applySummonChain name (int zoneIndex) (parseTributeNames tributeNames)

    [<When>]
    member _.``the active player tribute sets "(.*)" to zone (.*) tributing "(.*)"`` (name, zoneIndex, tributeNames) =
        applySetChain name (int zoneIndex) (parseTributeNames tributeNames)

    [<When>]
    member _.``the active player enters Battle Phase`` () =
        match Duel.apply (requireState ()) enterBattlePhase with
        | Ok next ->
            state <- Some (passThroughFastActionWindows next)
            applyError <- None
        | Error e -> failwith $"Expected Ok from EnterBattlePhase, got Error {e}"

    [<When>]
    member _.``the active player enters Battle Phase allowing for fastActions`` () =
        match Duel.apply (requireState ()) enterBattlePhase with
        | Ok next ->
            state <- Some next
            applyError <- None
        | Error e -> failwith $"Expected Ok from EnterBattlePhase, got Error {e}"

    [<When>]
    member _.``the active player attempts to enter Battle Phase`` () =
        match Duel.apply (requireState ()) enterBattlePhase with
        | Ok _ -> failwith "Expected Error from EnterBattlePhase, got Ok"
        | Error e -> applyError <- Some e

    [<When>]
    member _.``the active player enters Main Phase 2`` () =
        match Duel.apply (requireState ()) enterMainPhase2 with
        | Ok next ->
            state <- Some (passThroughFastActionWindows next)
            applyError <- None
        | Error e -> failwith $"Expected Ok from EnterMainPhase2, got Error {e}"

    [<When>]
    member _.``the active player enters Main Phase 2 allowing for fastActions`` () =
        match Duel.apply (requireState ()) enterMainPhase2 with
        | Ok next ->
            state <- Some next
            applyError <- None
        | Error e -> failwith $"Expected Ok from EnterMainPhase2, got Error {e}"

    [<When>]
    member _.``the active player attempts to enter Main Phase 2`` () =
        match Duel.apply (requireState ()) enterMainPhase2 with
        | Ok _ -> failwith "Expected Error from EnterMainPhase2, got Ok"
        | Error e -> applyError <- Some e

    [<When>]
    member _.``the active player attempts to place deck card "(.*)"`` (cardName) =
        match Duel.apply (requireState ()) (SelectTarget (Target.Card (lookupCardId cardName))) with
        | Ok _ -> failwith $"Expected Error from SelectTarget card {cardName}, got Ok"
        | Error e -> applyError <- Some e

    [<Given>]
    [<When>]
    member _.``the game is in damage phase during attack from zone (.*) targeting opponent "(.*)"`` (zoneIndex, defenderName) =
        let current = requireState ()
        let defenderCardId = lookupCardId defenderName

        state <-
            Some(
                setDamagePhase
                    current
                    (int zoneIndex)
                    (AttackTarget.Monster defenderCardId)
                    DamageTiming.Start
            )

        applyError <- None

    [<Given>]
    [<When>]
    member _.``the active player ends their turn`` () =
        match Duel.apply (requireState ()) endTurn with
        | Ok next ->
            state <- Some (passThroughFastActionWindows next)
            applyError <- None
        | Error e -> failwith $"Expected Ok from EnterEndPhase, got Error {e}"

    [<When>]
    member _.``the active player ends their turn allowing for fastActions`` () =
        match Duel.apply (requireState ()) endTurn with
        | Ok next ->
            state <- Some next
            applyError <- None
        | Error e -> failwith $"Expected Ok from EnterEndPhase, got Error {e}"

    [<Given>]
    [<When>]
    member _.``turns advance until turn (.*)`` (turnNumber) =
        let target = int turnNumber
        let mutable current = requireState ()

        while Positive.value current.Board.TurnNumber < target do
            match Duel.apply current endTurn with
            | Ok next -> current <- passThroughFastActionWindows next
            | Error e -> failwith $"Expected Ok from EnterEndPhase while advancing to turn {target}, got Error {e}"

        if Positive.value current.Board.TurnNumber <> target then
            failwith $"Expected turn {target} after advancing, got {Positive.value current.Board.TurnNumber}"

        state <- Some current
        applyError <- None

    [<When>]
    member _.``the active player attempts to end their turn`` () =
        match Duel.apply (requireState ()) endTurn with
        | Ok _ -> failwith "Expected Error from EnterEndPhase, got Ok"
        | Error e -> applyError <- Some e

    [<Then>]
    member _.``player (.*) has (.*) cards in deck`` (player, count) =
        Assert.Equal(int count, deckCount (requireState ()) (parsePlayer player))

    [<Then>]
    member _.``player (.*) has (.*) cards in hand`` (player, count) =
        Assert.Equal(int count, handCount (requireState ()) (parsePlayer player))

    [<Then>]
    member _.``player (.*) has (.*) life points`` (player, lifePoints) =
        let current = requireState ()
        Assert.Equal(int lifePoints, PlayerPair.get (parsePlayer player) current.Board.LifePoints)

    [<Then>]
    member _.``the game creation fails with DeckTooSmall`` () =
        match setupError with
        | Some (DeckTooSmall (_, 5, _)) -> ()
        | _ -> failwith $"Expected DeckTooSmall (_, 5, _), got {setupError}"

    [<Then>]
    member _.``the active player is player (.*)`` (player) =
        Assert.Equal(parsePlayer player, Duel.answeringPlayer (requireState ()))

    [<Then>]
    member _.``the phase is Main Phase 1`` () =
        Assert.Equal(MainPhase1, (requireState ()).Board.Phase)

    [<Then>]
    member _.``the phase is Battle Phase`` () =
        match (requireState ()).Board.Phase with
        | BattlePhase _ -> ()
        | phase -> failwith $"Expected Battle Phase, got {phase}"

    [<Then>]
    member _.``the phase is Battle Phase Start`` () =
        Assert.Equal(BattlePhase BattleStep.Start, (requireState ()).Board.Phase)

    [<Then>]
    member _.``the phase is Battle Phase Battle`` () =
        Assert.Equal(BattlePhase BattleStep.Battle, (requireState ()).Board.Phase)

    [<Then>]
    member _.``the phase is Battle Phase End`` () =
        Assert.Equal(BattlePhase BattleStep.End, (requireState ()).Board.Phase)

    [<Then>]
    member _.``the phase is Main Phase 2`` () =
        Assert.Equal(MainPhase2, (requireState ()).Board.Phase)

    [<Then>]
    member _.``the phase is End Phase`` () =
        Assert.Equal(EndPhase, (requireState ()).Board.Phase)

    [<Then>]
    member _.``the phase is Draw Phase`` () =
        Assert.Equal(DrawPhase, (requireState ()).Board.Phase)

    [<Then>]
    member _.``turn number is (.*)`` (turnNumber) =
        Assert.Equal(int turnNumber, Positive.value (requireState ()).Board.TurnNumber)

    [<Then>]
    member _.``available actions include EnterEndPhase`` () =
        Assert.Contains(endTurn, Duel.actions (requireState ()))

    [<Then>]
    member _.``available actions include EnterBattlePhase`` () =
        Assert.Contains(enterBattlePhase, Duel.actions (requireState ()))

    [<Then>]
    member _.``available actions include EnterMainPhase2`` () =
        Assert.Contains(enterMainPhase2, Duel.actions (requireState ()))

    [<Then>]
    member _.``EnterMainPhase2 is not available`` () =
        Assert.DoesNotContain(enterMainPhase2, Duel.actions (requireState ()))

    [<Then>]
    member _.``the chain is empty`` () =
        Assert.True((requireState ()).Chain.IsEmpty)

    [<Then>]
    member _.``the chain is not empty`` () =
        Assert.False((requireState ()).Chain.IsEmpty)

    [<Then>]
    member _.``available actions do not include Pass`` () =
        Assert.DoesNotContain(Pass, Duel.actions (requireState ()))

    [<Then>]
    member _.``available actions include Pass`` () =
        Assert.Contains(Pass, Duel.actions (requireState ()))

    [<Then>]
    member _.``a fast-action window is open`` () =
        Assert.Contains(Pass, Duel.actions (requireState ()))

    [<When>]
    member _.``the active player passes`` () =
        applyActionExpectOk Pass

    [<When>]
    member _.``the active player attempts to pass`` () =
        applyActionExpectError Pass

    [<When>]
    member _.``the active player activates "(.*)" from hand allowing for fastActions`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        applyActivateFromHandCompletingZoneWithoutResolving card.Data.id

    [<Then>]
    member _.``EnterBattlePhase is not available`` () =
        Assert.DoesNotContain(enterBattlePhase, Duel.actions (requireState ()))

    [<Then>]
    member _.``EnterEndPhase is not available`` () =
        Assert.DoesNotContain(endTurn, Duel.actions (requireState ()))

    [<Then>]
    member _.``only EnterEndPhase is available`` () =
        Assert.Equal<list<Action>>([ endTurn ], Duel.actions (requireState ()))

    [<Then>]
    member _.``no actions are available`` () =
        Assert.Empty(Duel.actions (requireState ()))

    [<Then>]
    member _.``the game is not over`` () =
        Assert.Equal(None, (requireState ()).Board.GameOver)

    [<Then>]
    member _.``both players have 5 empty monster zones`` () =
        let current = requireState ()

        let assertEmptyZones (player: PlayerId) =
            Assert.Equal<ZoneRow<Board.FieldMonster>>(ZoneRow.empty, (PlayerPair.get player current.Board.Zones).MonsterZones)

        assertEmptyZones Player1
        assertEmptyZones Player2

    [<Then>]
    member _.``player (.*) has 5 empty spell trap zones`` (playerName) =
        let current = requireState ()
        let player = parsePlayer playerName
        let zones = PlayerPair.get player current.Board.Zones

        Assert.Equal<ZoneRow<Board.FieldSpellTrap>>(ZoneRow.empty, zones.SpellTrapZones)

    [<Then>]
    member _.``player (.*) field zone is empty`` (playerName) =
        let current = requireState ()
        let player = parsePlayer playerName
        Assert.True(BoardQueries.isFieldZoneEmpty (PlayerPair.get player current.Board.Zones))

    [<Given>]
    [<When>]
    member _.``player (.*) spell trap zone (.*) has face-down spell "(.*)"`` (playerName, zoneIndex, name) =
        let current = requireState ()
        let player = parsePlayer playerName

        state <-
            Some(
                placeSpellTrapInZone
                    current
                    player
                    (int zoneIndex)
                    name
                    FaceDown
            )

    [<Given>]
    [<When>]
    member _.``the active player has spell "(.*)" in hand`` (name) =
        let current = requireState ()
        let card = spellCardForHand name
        state <- Some (addSpellToHand current (Duel.answeringPlayer current) card)

    [<Given>]
    [<When>]
    member _.``player (.*) has spell "(.*)" in hand`` (playerName, name) =
        let current = requireState ()
        let player = parsePlayer playerName
        let card = spellCardForHand name
        state <- Some (addSpellToHand current player card)

    [<Given>]
    [<When>]
    member _.``the active player has trap "(.*)" in hand`` (name) =
        let current = requireState ()
        let card = trapCardForHand name
        state <- Some (addSpellToHand current (Duel.answeringPlayer current) card)

    [<Given>]
    [<When>]
    member _.``player (.*) spell trap zone (.*) has face-down trap "(.*)" set on turn (.*)``
        (playerName, zoneIndex, name, setOnTurn)
        =
        let current = requireState ()
        let player = parsePlayer playerName

        state <-
            Some(
                placeFaceDownTrapInZone
                    current
                    player
                    (int zoneIndex)
                    name
                    (int setOnTurn)
            )

    [<Given>]
    [<When>]
    member _.``player (.*) spell trap zone (.*) has face-up trap "(.*)"`` (playerName, zoneIndex, name) =
        let current = requireState ()
        let player = parsePlayer playerName

        state <-
            Some(
                placeFaceUpTrapInZone
                    current
                    player
                    (int zoneIndex)
                    name
            )

    [<Given>]
    [<When>]
    member _.``player (.*) spell trap zone (.*) has face-up trap "(.*)" set on turn (.*)`` (playerName, zoneIndex, name, setOnTurn) =
        let current = requireState ()

        state <-
            Some(
                placeFaceUpTrapSetOnTurnInZone
                    current
                    (parsePlayer playerName)
                    (int zoneIndex)
                    name
                    (Some (int setOnTurn))
            )

    [<Given>]
    [<When>]
    member _.``player (.*) spell trap zone (.*) has face-up spell "(.*)"`` (playerName, zoneIndex, name) =
        let current = requireState ()
        let player = parsePlayer playerName

        state <-
            Some(
                placeSpellTrapInZone
                    current
                    player
                    (int zoneIndex)
                    name
                    FaceUp
            )

    [<Given>]
    [<When>]
    member _.``player (.*) spell trap zone (.*) has face-down test trap "(.*)" for monster "(.*)" set on turn (.*)``
        (playerName, zoneIndex, trapName, targetMonsterName, setOnTurn)
        =
        let current = requireState ()
        let player = parsePlayer playerName

        state <-
            Some(
                placeFaceDownTestTrapInZone
                    current
                    player
                    (int zoneIndex)
                    trapName
                    targetMonsterName
                    (int setOnTurn)
            )

    [<Given>]
    [<When>]
    member _.``the active player has field spell "(.*)" in hand`` (name) =
        let current = requireState ()
        state <- Some (addFieldSpellToHand current (Duel.answeringPlayer current) name)

    [<Given>]
    [<When>]
    member _.``the active player has beast monster "(.*)" with (.*) atk and (.*) def in hand`` (name, attack, defense) =
        let current = requireState ()
        state <- Some (addBeastMonsterToHand current (Duel.answeringPlayer current) name (int attack) (int defense))

    [<Given>]
    [<When>]
    member _.``the active player has zombie monster "(.*)" with (.*) atk and (.*) def in hand`` (name, attack, defense) =
        let current = requireState ()
        state <- Some (addTypedMonsterToHand current (Duel.answeringPlayer current) name (int attack) (int defense) 1 Zombie)

    [<Given>]
    [<When>]
    member _.``the active player has dinosaur monster "(.*)" with (.*) atk and (.*) def in hand`` (name, attack, defense) =
        let current = requireState ()
        state <- Some (addTypedMonsterToHand current (Duel.answeringPlayer current) name (int attack) (int defense) 4 Dinosaur)

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-down defense dinosaur monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeTypedMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceDownDefense
                    name
                    (int atk)
                    (int def)
                    6
                    Dinosaur
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up attack rock monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()

        state <-
            Some(
                placeTypedMonsterInZoneWithStats
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    3
                    Rock
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-up attack zombie monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, atk, def) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        state <-
            Some(
                placeTypedMonsterInZoneWithStats
                    current
                    opponent
                    (int zoneIndex)
                    FaceUpAttack
                    name
                    (int atk)
                    (int def)
                    1
                    Zombie
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<When>]
    member _.``the active player sets spell trap "(.*)"`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        applyActionExpectOkPassingWindows (Action.Set card.Data.id)

    [<When>]
    member _.``the active player sets spell trap "(.*)" to zone (\d+)`` (name, zoneIndex) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name

        match Duel.apply current (Action.Set card.Data.id) with
        | Error e -> failwith $"Expected Ok from Set, got Error {e}"
        | Ok afterDeclare ->
            match Duel.apply afterDeclare (SelectTarget (Target.SpellTrapZone (int zoneIndex))) with
            | Ok next ->
                state <- Some (passThroughFastActionWindows next)
                applyError <- None
            | Error e -> failwith $"Expected Ok from SelectTarget spell/trap zone {zoneIndex}, got Error {e}"

    [<When>]
    member _.``the active player sets spell trap "(.*)" to zone (\d+) allowing for fastActions`` (name, zoneIndex) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name

        match Duel.apply current (Action.Set card.Data.id) with
        | Error e -> failwith $"Expected Ok from Set, got Error {e}"
        | Ok afterDeclare ->
            match Duel.apply afterDeclare (SelectTarget (Target.SpellTrapZone (int zoneIndex))) with
            | Ok next ->
                state <- Some next
                applyError <- None
            | Error e -> failwith $"Expected Ok from SelectTarget spell/trap zone {zoneIndex}, got Error {e}"

    [<When>]
    member _.``the active player activates "(.*)" from set zone`` (name) =
        let current = requireState ()
        let card = findCardByName current name
        applyActionExpectOkPassingWindows (Activate card.Data.id)

    [<When>]
    member _.``the active player activates "(.*)" from set zone allowing for fastActions`` (name) =
        let current = requireState ()
        let card = findCardByName current name

        match Duel.apply current (Activate card.Data.id) with
        | Ok next ->
            state <- Some next
            applyError <- None
        | Error e -> failwith $"Expected Ok from Activate, got Error {e}"

    [<When>]
    member _.``the active player activates "(.*)" from hand`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        applyActivateFromHandCompletingZone card.Data.id

    [<When>]
    member _.``the active player attempts to activate "(.*)" from hand`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        applyActionExpectError (Activate card.Data.id)

    [<When>]
    member _.``the active player attempts to activate "(.*)" from set zone`` (name) =
        let current = requireState ()
        let card = findCardByName current name
        applyActionExpectError (Activate card.Data.id)

    [<When>]
    member _.``the active player attempts to set spell trap "(.*)"`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        applyActionExpectError (Action.Set card.Data.id)

    [<Given>]
    [<When>]
    member _.``player (.*) field zone has face-down field spell "(.*)"`` (playerName, name) =
        let current = requireState ()
        let player = parsePlayer playerName

        state <-
            Some(
                placeFieldSpell
                    current
                    player
                    name
                    FaceDown
            )

    [<Then>]
    member _.``zone (.*) has effective attack (.*) and defense (.*)`` (zoneIndex, expectedAttack, expectedDefense) =
        let current = requireState ()
        let attack, defense = effectiveMonsterStats current current.Board.PlayerTurn (int zoneIndex)
        Assert.Equal(int expectedAttack, attack)
        Assert.Equal(int expectedDefense, defense)

    [<Given>]
    [<When>]
    member _.``zone (.*) monster has OriginalAttackDefense (.*) and (.*)`` (zoneIndex, attack, defense) =
        let current = requireState ()

        state <-
            Some(
                appendModificationsToMonsterInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    [ OriginalAttackDefense (int attack, int defense, testModificationSource) ]
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) monster has SwapAttackAndDefense`` (zoneIndex) =
        let current = requireState ()

        state <-
            Some(
                appendModificationsToMonsterInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    [ SwapAttackAndDefense testModificationSource ]
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) monster has AttackIncrease (.*)`` (zoneIndex, amount) =
        let current = requireState ()

        state <-
            Some(
                appendModificationsToMonsterInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    [ AttackIncrease (int amount, testModificationSource) ]
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) monster has AttackDecrease (.*)`` (zoneIndex, amount) =
        let current = requireState ()

        state <-
            Some(
                appendModificationsToMonsterInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    [ AttackDecrease (int amount, testModificationSource) ]
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) monster has DefenseDecrease (.*)`` (zoneIndex, amount) =
        let current = requireState ()

        state <-
            Some(
                appendModificationsToMonsterInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    [ DefenseDecrease (int amount, testModificationSource) ]
            )

    [<When>]
    member _.``modifications from the test source are removed from zone (.*)`` (zoneIndex) =
        let current = requireState ()

        state <-
            Some(
                removeModificationsFromSourceInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    testModificationSource
            )

    [<Then>]
    member _.``opponent zone (.*) has effective attack (.*) and defense (.*)`` (zoneIndex, expectedAttack, expectedDefense) =
        let current = requireState ()
        let opponent = opponentOf current.Board.PlayerTurn
        let attack, defense = effectiveMonsterStats current opponent (int zoneIndex)
        Assert.Equal(int expectedAttack, attack)
        Assert.Equal(int expectedDefense, defense)

    [<Given>]
    [<When>]
    member _.``Wasteland is active`` () =
        let current = requireState ()
        state <- Some (placeFieldSpell current (Duel.answeringPlayer current) "Wasteland" FaceDown)

        let afterSet = requireState ()
        let card = findCardByName afterSet "Wasteland"

        match Duel.apply afterSet (Activate card.Data.id) with
        | Ok next ->
            state <- Some (passThroughFastActionWindows next)
            applyError <- None
        | Error e -> failwith $"Expected Ok from activating Wasteland, got Error {e}"

    [<Given>]
    [<When>]
    member _.``player (.*) field zone has face-up field spell "(.*)"`` (playerName, name) =
        let current = requireState ()
        let player = parsePlayer playerName

        state <-
            Some(
                placeFieldSpell
                    current
                    player
                    name
                    FaceUp
            )

    [<Then>]
    member _.``card "(.*)" is in player (.*) spell trap zone (.*)`` (name, playerName, zoneIndex) =
        let current = requireState ()
        let player = parsePlayer playerName
        let cardId = lookupCardId name

        match BoardQueries.findCardLocation current.Board cardId with
        | Some (BoardQueries.OnField (locatedPlayer, FieldZone.SpellTrapZone locatedZoneIndex)) when locatedPlayer = player && locatedZoneIndex = int zoneIndex ->
            ()
        | location -> failwith $"Expected {name} in player {player} spell trap zone {zoneIndex}, got {location}"

    [<Then>]
    member _.``card "(.*)" is in player (.*) field zone`` (name, playerName) =
        let current = requireState ()
        let player = parsePlayer playerName
        let cardId = lookupCardId name

        match BoardQueries.findCardLocation current.Board cardId with
        | Some (BoardQueries.OnField (locatedPlayer, FieldSpellZone)) when locatedPlayer = player -> ()
        | location -> failwith $"Expected {name} in player {player} field zone, got {location}"

    [<Then>]
    member _.``player (.*) has an empty spell trap zone (.*)`` (playerName, zoneIndex) =
        let current = requireState ()
        let player = parsePlayer playerName
        Assert.Equal(None, zoneSlot (int zoneIndex) (PlayerPair.get player current.Board.Zones).SpellTrapZones)

    [<Given>]
    [<When>]
    member _.``player (.*) spell trap zones (.*) are occupied`` (playerName: string, zoneSpec: string) =
        let current = requireState ()
        let player = parsePlayer playerName

        let zoneIndices =
            zoneSpec.Split(',')
            |> Array.map (fun s -> int (s.Trim()))
            |> Array.toList

        state <- Some (occupySpellTrapZones current player zoneIndices)

    [<Then>]
    member _.``card "(.*)" is face-down in player (.*) spell trap zone (.*)`` (name, playerName, zoneIndex) =
        let current = requireState ()
        let player = parsePlayer playerName

        match spellTrapZonePosition current player (int zoneIndex) with
        | Some FaceDown -> ()
        | other -> failwith $"Expected face-down spell in zone {zoneIndex}, got {other}"

        let cardId = lookupCardId name

        match BoardQueries.findCardLocation current.Board cardId with
        | Some (BoardQueries.OnField (locatedPlayer, FieldZone.SpellTrapZone locatedZoneIndex)) when locatedPlayer = player && locatedZoneIndex = int zoneIndex ->
            ()
        | location -> failwith $"Expected {name} in player {player} spell trap zone {zoneIndex}, got {location}"

    [<Then>]
    member _.``card "(.*)" is face-down in player (.*) field zone`` (name, playerName) =
        let current = requireState ()
        let player = parsePlayer playerName

        match fieldZonePosition current player with
        | Some FaceDown -> ()
        | other -> failwith $"Expected face-down field spell, got {other}"

        let cardId = lookupCardId name

        match BoardQueries.findCardLocation current.Board cardId with
        | Some (BoardQueries.OnField (locatedPlayer, FieldSpellZone)) when locatedPlayer = player -> ()
        | location -> failwith $"Expected {name} in player {player} field zone, got {location}"

    [<Then>]
    member _.``available actions include SetSpellTrap for "(.*)"`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        Assert.True(hasSetSpellTrapAction current card.Data.id)

    [<Then>]
    member _.``available actions include SelectSpellTrapZone for zone (.*)`` (zoneIndex) =
        Assert.True(hasSelectSpellTrapZoneChoice (requireState ()) (int zoneIndex))

    [<Then>]
    member _.``pending zone selection is required`` () =
        Assert.True(pendingResolutionHasChoices (requireState ()))

    [<Then>]
    member _.``no pending zone selection is required`` () =
        Assert.False(pendingResolutionHasChoices (requireState ()))

    [<When>]
    member _.``the active player selects player (\d+) allowing for fastActions`` (playerName) =
        let player = parsePlayer playerName
        applyActionExpectOk (SelectTarget (Target.Player player))

    [<When>]
    member _.``the active player selects player (\d+)`` (playerName) =
        let player = parsePlayer playerName
        applyActionExpectOkPassingWindows (SelectTarget (Target.Player player))

    [<Then>]
    member _.``pending player selection is required`` () =
        Assert.True(pendingResolutionHasChoices (requireState ()))

    [<Then>]
    member _.``Activate is not available for "(.*)"`` (name) =
        let current = requireState ()
        let cardId = lookupCardId name
        Assert.False(hasActivateAction current cardId)

    [<Then>]
    member _.``Activate is available for "(.*)"`` (name) =
        let current = requireState ()
        let cardId = lookupCardId name
        Assert.True(hasActivateAction current cardId)

    [<Then>]
    member _.``available actions include Activate for "(.*)"`` (name) =
        let current = requireState ()
        let cardId = lookupCardId name
        Assert.Contains(Activate cardId, Duel.actions current)

    [<Then>]
    member _.``SpecialSummon is not available for "(.*)"`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        Assert.False(hasSpecialSummonAction current card.Data.id)

    [<Then>]
    member _.``SpecialSummon is available for "(.*)"`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        Assert.True(hasSpecialSummonAction current card.Data.id)

    [<When>]
    member _.``the active player special summons "(.*)"`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        applyActionExpectOk (SpecialSummon card.Data.id)

    [<When>]
    member _.``the active player selects summon position Face-Up Attack`` () =
        applyActionExpectOk (SelectSummonPosition FaceUpAttack)

    [<When>]
    member _.``the active player selects summon position Face-Up Defense`` () =
        applyActionExpectOk (SelectSummonPosition FaceUpDefense)

    [<Then>]
    member _.``neither player has used normal summon this turn`` () =
        let current = requireState ()
        Assert.Equal(None, (PlayerPair.get Player1 current.Board.Zones).NormalSummonOnTurn)
        Assert.Equal(None, (PlayerPair.get Player2 current.Board.Zones).NormalSummonOnTurn)

    [<Then>]
    member _.``player (.*) deck list length is still (.*)`` (player, count) =
        let expected = int count

        match parsePlayer player with
        | Player1 -> Assert.Equal(expected, player1Deck.Length)
        | Player2 -> Assert.Equal(expected, player2Deck.Length)

    [<Then>]
    member _.``player (.*) in-game deck order differs from the ordered input deck`` (player) =
        let current = requireState ()
        let playerId = parsePlayer player
        let zones = PlayerPair.get playerId current.Board.Zones

        let inputDeck =
            match playerId with
            | Player1 -> player1Deck
            | Player2 -> player2Deck

        let inputIds = inputDeck |> List.map (fun card -> card.Data.id)

        let inGameIds =
            (zones.Hand @ zones.Deck)
            |> List.map (fun card -> card.id)

        if inputIds = inGameIds then
            failwith "Expected in-game deck order to differ from input deck order"

    [<Then>]
    member _.``the action fails with GameIsOver`` () =
        match applyError with
        | Some GameIsOver -> ()
        | _ -> failwith $"Expected GameIsOver, got {applyError}"

    [<Then>]
    member _.``the action fails with ActionNotAvailable EnterEndPhase`` () =
        match applyError with
        | Some (ActionNotAvailable (EnterEndPhase)) -> ()
        | _ -> failwith $"Expected ActionNotAvailable EnterEndPhase, got {applyError}"

    [<Then>]
    member _.``zone (.*) has a face-up defense monster "(.*)"`` (zoneIndex, name) =
        let current = requireState ()
        let player = (Duel.answeringPlayer current)

        match monsterZoneAt current player (int zoneIndex) with
        | Some { Position = FaceUpDefense; Card = card } ->
            match card.info with
            | CardInfo.Monster (cardName, _, _, _, _, _) -> Assert.Equal(name, cardName)
            | _ -> failwith $"Expected monster named {name} in zone {zoneIndex}"
        | other -> failwith $"Expected face-up defense monster {name} in zone {zoneIndex}, got {other}"

    [<Then>]
    member _.``zone (.*) has a face-up attack monster "(.*)"`` (zoneIndex, name) =
        let current = requireState ()
        let player = (Duel.answeringPlayer current)

        match monsterZoneAt current player (int zoneIndex) with
        | Some { Position = FaceUpAttack; Card = card } ->
            match card.info with
            | CardInfo.Monster (cardName, _, _, _, _, _) -> Assert.Equal(name, cardName)
            | _ -> failwith $"Expected monster named {name} in zone {zoneIndex}"
        | other -> failwith $"Expected face-up attack monster {name} in zone {zoneIndex}, got {other}"

    [<Then>]
    member _.``zone (.*) has a face-down defense monster "(.*)"`` (zoneIndex, name) =
        let current = requireState ()
        let player = (Duel.answeringPlayer current)

        match monsterZoneAt current player (int zoneIndex) with
        | Some { Position = FaceDownDefense; Card = card } ->
            match card.info with
            | CardInfo.Monster (cardName, _, _, _, _, _) -> Assert.Equal(name, cardName)
            | _ -> failwith $"Expected monster named {name} in zone {zoneIndex}"
        | other -> failwith $"Expected face-down defense monster {name} in zone {zoneIndex}, got {other}"

    [<Then>]
    member _.``the active player has used normal summon this turn`` () =
        let current = requireState ()

        Assert.Equal(
            Some current.Board.TurnNumber,
            (PlayerPair.get (Duel.answeringPlayer current) current.Board.Zones).NormalSummonOnTurn
        )

    [<Then>]
    member _.``the active player has (.*) cards in hand`` (count) =
        Assert.Equal(int count, handCount (requireState ()) (Duel.answeringPlayer (requireState ())))

    [<When>]
    [<Then>]
    member _.``available actions include normal summon of "(.*)"`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        Assert.True(hasNormalSummonStarter current card.Data.id)

    [<When>]
    [<Then>]
    member _.``available actions include set monster "(.*)"`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        Assert.True(hasSetMonsterStarter current card.Data.id)

    [<When>]
    [<Then>]
    member _.``available actions include tribute of "(.*)"`` (name) =
        let current = requireState ()
        Assert.True(hasTributeChoice current (lookupCardId name))

    [<When>]
    [<Then>]
    member _.``available actions include select zone (.*)`` (zoneIndex) =
        Assert.True(hasSelectZoneChoice (requireState ()) (int zoneIndex))

    [<When>]
    [<Then>]
    member _.``available actions include normal summon of "(.*)" to zone (.*)`` (name, zoneIndex) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        Assert.True(hasNormalSummonStarter current card.Data.id)

        match Duel.apply current (NormalSummon card.Data.id) with
        | Ok afterDeclare -> Assert.True(hasSelectZoneChoice afterDeclare (int zoneIndex))
        | Error e -> failwith $"Expected Ok from NormalSummon, got Error {e}"

    [<When>]
    [<Then>]
    member _.``available actions include set monster "(.*)" to zone (.*)`` (name, zoneIndex) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        Assert.True(hasSetMonsterStarter current card.Data.id)

        match Duel.apply current (Action.Set card.Data.id) with
        | Ok afterDeclare -> Assert.True(hasSelectZoneChoice afterDeclare (int zoneIndex))
        | Error e -> failwith $"Expected Ok from Set, got Error {e}"

    [<When>]
    [<Then>]
    member _.``available actions include tribute summon of "(.*)" to zone (.*) tributing "(.*)"`` (name, zoneIndex, tributeNames) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        Assert.True(hasNormalSummonStarter current card.Data.id)

        for tributeId in parseTributeNames tributeNames do
            Assert.True(hasTributeChoice current tributeId)

        Assert.True(hasSelectZoneChoice current (int zoneIndex))

    [<When>]
    [<Then>]
    member _.``available actions include tribute set of "(.*)" to zone (.*) tributing "(.*)"`` (name, zoneIndex, tributeNames) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        Assert.True(hasSetMonsterStarter current card.Data.id)

        for tributeId in parseTributeNames tributeNames do
            Assert.True(hasTributeChoice current tributeId)

        Assert.True(hasSelectZoneChoice current (int zoneIndex))

    [<When>]
    [<Then>]
    member _.``no tribute summon or set actions for "(.*)"`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        Assert.True(hasNoSummonOrSetStartersForCard current card)

    [<When>]
    [<Then>]
    member _.``normal summon of "(.*)" is not available`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        Assert.False(hasNormalSummonStarter current card.Data.id)
        Assert.False(hasSetMonsterStarter current card.Data.id)

    [<Then>]
    member _.``normal summon of "(.*)" is available`` (name) =
        let current = requireState ()
        let card = findHandCardByName current (Duel.answeringPlayer current) name
        Assert.True(hasNormalSummonStarter current card.Data.id)

    [<Then>]
    member _.``select zone (.*) is not available`` (zoneIndex) =
        Assert.False(hasSelectZoneChoice (requireState ()) (int zoneIndex))

    [<Then>]
    member _.``unknown tribute is not available`` () =
        let unknownId = System.Guid.NewGuid()
        Assert.False(Duel.actions (requireState ()) |> List.contains (SelectTarget (Target.Card unknownId)))

    [<Then>]
    member _.``tribute of "(.*)" is not available`` (name) =
        Assert.False(hasTributeChoice (requireState ()) (lookupCardId name))

    [<When>]
    [<Then>]
    member _.``no normal summon or set actions are available`` () =
        Assert.False(hasSummonOrSetActions (requireState ()))

    [<Then>]
    member _.``available normal summon actions count is (.*)`` (count) =
        Assert.Equal(int count, countNormalSummonActions (requireState ()))

    [<Then>]
    member _.``available set monster actions count is (.*)`` (count) =
        Assert.Equal(int count, countSetMonsterActions (requireState ()))

    [<Then>]
    member _.``every available action succeeds when applied`` () =
        Assert.True(allAvailableActionsSucceed (requireState ()))

    [<Then>]
    member _.``flip monster in zone (.*) is not available`` (zoneIndex) =
        Assert.False(hasFlipMonsterAction (requireState ()) (int zoneIndex))

    [<Then>]
    member _.``change position of monster in zone (.*) is not available`` (zoneIndex) =
        Assert.False(hasChangePositionAction (requireState ()) (int zoneIndex))

    [<Then>]
    member _.``the action fails with NotAMonster`` () =
        match applyError with
        | Some (NotAMonster _) -> ()
        | _ -> failwith $"Expected NotAMonster, got {applyError}"

    [<Then>]
    member _.``the action fails with NormalSummonAlreadyUsed`` () =
        match applyError with
        | Some NormalSummonAlreadyUsed -> ()
        | _ -> failwith $"Expected NormalSummonAlreadyUsed, got {applyError}"

    [<Then>]
    member _.``the action fails with ZoneOccupied (.*)`` (zoneIndex) =
        match applyError with
        | Some (ZoneOccupied zi) when zi = int zoneIndex -> ()
        | _ -> failwith $"Expected ZoneOccupied {zoneIndex}, got {applyError}"

    [<Then>]
    member _.``the action fails with CardNotInHand`` () =
        match applyError with
        | Some (CardNotInHand _) -> ()
        | _ -> failwith $"Expected CardNotInHand, got {applyError}"

    [<Then>]
    member _.``the action fails with InvalidZoneIndex (.*)`` (zoneIndex) =
        let zi = int zoneIndex

        match applyError with
        | Some (InvalidZoneIndex z) when z = zi -> ()
        | Some (CardNotOnField _) when zi < 0 || zi >= 5 -> ()
        | _ -> failwith $"Expected InvalidZoneIndex {zoneIndex}, got {applyError}"

    [<When>]
    [<Then>]
    member _.``available actions include flip monster in zone (.*)`` (zoneIndex) =
        Assert.True(hasFlipMonsterAction (requireState ()) (int zoneIndex))

    [<When>]
    [<Then>]
    member _.``available actions include change position of monster in zone (.*)`` (zoneIndex) =
        Assert.True(hasChangePositionAction (requireState ()) (int zoneIndex))

    [<Then>]
    member _.``the action fails with MonsterSummonedThisTurn (.*)`` (zoneIndex) =
        let current = requireState ()

        let cardId =
            match cardIdFromActivePlayerMonsterZone current (int zoneIndex) with
            | Some id -> id
            | None -> failwith $"Expected monster in zone {zoneIndex}"

        match applyError with
        | Some (MonsterSummonedThisTurn id) when id = cardId -> ()
        | _ -> failwith $"Expected MonsterSummonedThisTurn for zone {zoneIndex}, got {applyError}"

    [<Then>]
    member _.``the action fails with PositionAlreadyChanged (.*)`` (zoneIndex) =
        let current = requireState ()

        let cardId =
            match cardIdFromActivePlayerMonsterZone current (int zoneIndex) with
            | Some id -> id
            | None -> failwith $"Expected monster in zone {zoneIndex}"

        match applyError with
        | Some (PositionAlreadyChanged id) when id = cardId -> ()
        | _ -> failwith $"Expected PositionAlreadyChanged for zone {zoneIndex}, got {applyError}"

    [<Then>]
    member _.``the action fails with InvalidPositionForFlip (.*)`` (zoneIndex) =
        let current = requireState ()

        let cardId =
            match cardIdFromActivePlayerMonsterZone current (int zoneIndex) with
            | Some id -> id
            | None -> failwith $"Expected monster in zone {zoneIndex}"

        match applyError with
        | Some (InvalidPositionForFlip id) when id = cardId -> ()
        | _ -> failwith $"Expected InvalidPositionForFlip for zone {zoneIndex}, got {applyError}"

    [<Then>]
    member _.``the action fails with InvalidPositionForChange (.*)`` (zoneIndex) =
        let current = requireState ()

        let cardId =
            match cardIdFromActivePlayerMonsterZone current (int zoneIndex) with
            | Some id -> id
            | None -> failwith $"Expected monster in zone {zoneIndex}"

        match applyError with
        | Some (InvalidPositionForChange id) when id = cardId -> ()
        | _ -> failwith $"Expected InvalidPositionForChange for zone {zoneIndex}, got {applyError}"

    [<Then>]
    member _.``the action fails with ZoneEmpty (.*)`` (zoneIndex) =
        let current = requireState ()
        let zi = int zoneIndex

        match applyError, monsterZoneAt current (Duel.answeringPlayer current) zi with
        | Some (ZoneEmpty z), _ when z = zi -> ()
        | Some (CardNotOnField _), None -> ()
        | _ -> failwith $"Expected ZoneEmpty {zoneIndex}, got {applyError}"

    [<Then>]
    member _.``the action fails with ActionNotAvailable FlipMonster`` () =
        match applyError with
        | Some (ActionNotAvailable (FlipSummon _)) -> ()
        | _ -> failwith $"Expected ActionNotAvailable FlipSummon, got {applyError}"

    [<Then>]
    member _.``the action fails with ActionNotAvailable NormalSummon`` () =
        match applyError with
        | Some (ActionNotAvailable (NormalSummon _)) -> ()
        | _ -> failwith $"Expected ActionNotAvailable NormalSummon, got {applyError}"

    [<Then>]
    member _.``the action fails with ActionNotAvailable SetMonster`` () =
        match applyError with
        | Some (ActionNotAvailable (Action.Set _)) -> ()
        | _ -> failwith $"Expected ActionNotAvailable Set, got {applyError}"

    [<Then>]
    member _.``the action fails with ActionNotAvailable SelectZone`` () =
        match applyError with
        | Some (ActionNotAvailable (SelectTarget (Target.MonsterZone _)))
        | Some (InvalidSelectTarget (Target.MonsterZone _)) -> ()
        | _ -> failwith $"Expected ActionNotAvailable or InvalidSelectTarget for monster zone, got {applyError}"

    [<Then>]
    member _.``the action fails with ActionNotAvailable Tribute`` () =
        match applyError with
        | Some (ActionNotAvailable (SelectTarget (Target.Card _))) -> ()
        | _ -> failwith $"Expected ActionNotAvailable SelectTarget Card, got {applyError}"

    [<Then>]
    member _.``the action fails with ActionNotAvailable PlaceDeckCard`` () =
        match applyError with
        | Some (ActionNotAvailable (SelectTarget (Target.Card _))) -> ()
        | _ -> failwith $"Expected ActionNotAvailable SelectTarget Card, got {applyError}"

    [<Then>]
    member _.``the action fails with ActionNotAvailable EnterMainPhase2`` () =
        match applyError with
        | Some (ActionNotAvailable (EnterMainPhase2)) -> ()
        | _ -> failwith $"Expected ActionNotAvailable EnterMainPhase2, got {applyError}"

    [<Then>]
    member _.``the action fails with ActionNotAvailable SetSpellTrap`` () =
        match applyError with
        | Some (ActionNotAvailable (Action.Set _)) -> ()
        | _ -> failwith $"Expected ActionNotAvailable Set, got {applyError}"

    [<Then>]
    member _.``the action fails with ActionNotAvailable Activate`` () =
        match applyError with
        | Some (ActionNotAvailable (Activate _)) -> ()
        | _ -> failwith $"Expected ActionNotAvailable Activate, got {applyError}"

    [<Then>]
    member _.``the action fails with CannotActivate`` () =
        match applyError with
        | Some (CannotActivate _) -> ()
        | _ -> failwith $"Expected CannotActivate, got {applyError}"

    [<Then>]
    member _.``the action fails with ActionNotAvailable Pass`` () =
        match applyError with
        | Some (ActionNotAvailable Pass) -> ()
        | _ -> failwith $"Expected ActionNotAvailable Pass, got {applyError}"

    [<Then>]
    member _.``the action fails with BattlePhaseNotAllowedOnTurnOne`` () =
        match applyError with
        | Some BattlePhaseNotAllowedOnTurnOne -> ()
        | _ -> failwith $"Expected BattlePhaseNotAllowedOnTurnOne, got {applyError}"

    [<Then>]
    member _.``the game is over`` () =
        Assert.True((requireState ()).Board.GameOver.IsSome)

    [<Then>]
    member _.``player (.*) wins by deck-out`` (player) =
        let winner = parsePlayer player
        let loser = opponentOf winner

        match (requireState ()).Board.GameOver with
        | Some (w, DeckOut l) when w = winner && l = loser -> ()
        | other -> failwith $"Expected Some ({winner}, DeckOut {loser}), got {other}"

    [<Then>]
    member _.``attempting to end turn fails with GameIsOver`` () =
        match Duel.apply (requireState ()) endTurn with
        | Ok _ -> failwith "Expected Error GameIsOver"
        | Error GameIsOver -> ()
        | Error e -> failwith $"Expected GameIsOver, got {e}"

    [<Then>]
    member _.``opponent zone (.*) is empty`` (zoneIndex) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        match monsterZoneAt current opponent (int zoneIndex) with
        | None -> ()
        | Some _ -> failwith $"Expected opponent zone {zoneIndex} to be empty"

    [<Then>]
    member _.``opponent zone (.*) has a face-up attack monster "(.*)"`` (zoneIndex, name) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        match monsterZoneAt current opponent (int zoneIndex) with
        | Some { Position = FaceUpAttack; Card = card } ->
            match card.info with
            | CardInfo.Monster (cardName, _, _, _, _, _) -> Assert.Equal(name, cardName)
            | _ -> failwith $"Expected monster named {name} in opponent zone {zoneIndex}"
        | other -> failwith $"Expected face-up attack monster {name} in opponent zone {zoneIndex}, got {other}"

    [<Then>]
    member _.``opponent zone (.*) has a face-up defense monster "(.*)"`` (zoneIndex, name) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        match monsterZoneAt current opponent (int zoneIndex) with
        | Some { Position = FaceUpDefense; Card = card } ->
            match card.info with
            | CardInfo.Monster (cardName, _, _, _, _, _) -> Assert.Equal(name, cardName)
            | _ -> failwith $"Expected monster named {name} in opponent zone {zoneIndex}"
        | other -> failwith $"Expected face-up defense monster {name} in opponent zone {zoneIndex}, got {other}"

    [<Then>]
    member _.``player (.*) graveyard top is "(.*)"`` (player, name) =
        let current = requireState ()
        let playerId = parsePlayer player

        match (PlayerPair.get playerId current.Board.Zones).Graveyard with
        | card :: _ ->
            match card.info with
            | CardInfo.Monster (cardName, _, _, _, _, _) -> Assert.Equal(name, cardName)
            | CardInfo.Spell (cardName, _) | CardInfo.Trap (cardName, _) -> Assert.Equal(name, cardName)
        | [] -> failwith $"Expected graveyard top for {player}, got empty graveyard"

    [<Then>]
    member _.``the game is over with player (.*) winning by life points`` (player) =
        let winner = parsePlayer player
        let loser = opponentOf winner

        match (requireState ()).Board.GameOver with
        | Some (w, LifePointsDepleted l) when w = winner && l = loser -> ()
        | other -> failwith $"Expected Some ({winner}, LifePointsDepleted {loser}), got {other}"

    [<Then>]
    member _.``the action fails with MonsterAlreadyAttacked (.*)`` (zoneIndex) =
        let current = requireState ()

        let cardId =
            match cardIdFromActivePlayerMonsterZone current (int zoneIndex) with
            | Some id -> id
            | None -> failwith $"Expected monster in zone {zoneIndex}"

        match applyError with
        | Some (MonsterAlreadyAttacked id) when id = cardId -> ()
        | _ -> failwith $"Expected MonsterAlreadyAttacked for zone {zoneIndex}, got {applyError}"

    [<Then>]
    member _.``the action fails with AttackerNotInAttackPosition (.*)`` (zoneIndex) =
        let current = requireState ()

        let cardId =
            match cardIdFromActivePlayerMonsterZone current (int zoneIndex) with
            | Some id -> id
            | None -> failwith $"Expected monster in zone {zoneIndex}"

        match applyError with
        | Some (AttackerNotInAttackPosition id) when id = cardId -> ()
        | _ -> failwith $"Expected AttackerNotInAttackPosition for zone {zoneIndex}, got {applyError}"

    [<Then>]
    member _.``the action fails with DirectAttackNotAllowed`` () =
        match applyError with
        | Some DirectAttackNotAllowed -> ()
        | _ -> failwith $"Expected DirectAttackNotAllowed, got {applyError}"

    [<Then>]
    member _.``the action fails with CannotAttackOwnMonster`` () =
        match applyError with
        | Some (CannotAttackOwnMonster _) -> ()
        | _ -> failwith $"Expected CannotAttackOwnMonster, got {applyError}"

    [<Then>]
    member _.``the action fails with DefenderNotFound`` () =
        match applyError with
        | Some (DefenderNotFound _) -> ()
        | _ -> failwith $"Expected DefenderNotFound, got {applyError}"

    [<Then>]
    member _.``direct attack is not available`` () =
        Assert.False(hasDirectAttackAction (requireState ()))

    [<Then>]
    member _.``available actions include Attack targeting opponent "(.*)"`` (defenderName) =
        Assert.True(hasAttackTargetingOpponentMonster (requireState ()) defenderName)

    [<Given>]
    member _.``player (.*) has an empty deck on turn (.*)`` (playerName, turnNumber) =
        resetCardRegistry ()
        let player = parsePlayer playerName
        let turn = int turnNumber

        state <-
            Some(
                buildMainPhaseGame player turn [] []
            )

    [<Given>]
    member _.``player (.*) deck top to bottom is (.*)`` (playerName, deckSpec) =
        resetCardRegistry ()
        let player = parsePlayer playerName
        let deck = buildOrderedDeck (parseQuotedCardNames deckSpec)
        let player1Deck, player2Deck = decksForPlayer player deck

        state <-
            Some(
                buildMainPhaseGame player 2 player1Deck player2Deck
            )

    [<Given>]
    [<When>]
    member _.``it is player (.*)'s turn in Battle Phase on turn (.*)`` (playerName, turnNumber) =
        let current = requireState ()
        let player = parsePlayer playerName
        let turn = int turnNumber

        state <-
            Some(
                withUpdatedBoardAndAnsweringPlayer
                    current
                    { current.Board with
                        PlayerTurn = player
                        TurnNumber = positive turn
                        Phase = BattlePhase BattleStep.Battle }
                    player
            )

    [<Given>]
    [<When>]
    member _.``it is player (.*)'s turn in Main Phase 1 on turn (.*)`` (playerName, turnNumber) =
        let current = requireState ()
        let player = parsePlayer playerName
        let turn = int turnNumber

        state <-
            Some(
                withUpdatedBoardAndAnsweringPlayer
                    current
                    { current.Board with
                        PlayerTurn = player
                        TurnNumber = positive turn
                        Phase = MainPhase1 }
                    player
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-down defense buff-flip monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, name, _atk, _def) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        state <-
            Some(
                placeBuffFlipLookReorderMonsterInZone
                    current
                    opponent
                    (int zoneIndex)
                    FaceDownDefense
                    name
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-down defense self-returner monster "(.*)"`` (zoneIndex, monsterName) =
        let current = requireState ()

        if monsterName <> "Self Returner" then
            failwith $"Expected Self Returner monster, got \"{monsterName}\""

        state <-
            Some(
                placeSelfReturnerInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceDownDefense
                    monsterName
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up attack illegal turn-ended monster "(.*)"`` (zoneIndex, monsterName) =
        let current = requireState ()

        if monsterName <> "Test Illegal TurnEnded" then
            failwith $"Expected Test Illegal TurnEnded monster, got \"{monsterName}\""

        state <-
            Some(
                placeTestIllegalTurnEndedMonsterInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    monsterName
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``player (.*) zone (.*) already has a face-down defense look-reorder monster "(.*)" with (.*) atk and (.*) def`` (playerName, zoneIndex, monsterName, attack, defense) =
        let current = requireState ()
        let player = parsePlayer playerName

        if monsterName <> "Big Eye" then
            failwith $"Expected Big Eye look-reorder monster, got \"{monsterName}\""

        state <-
            Some(
                placeBigEyeMonsterWithStats
                    current
                    player
                    (int zoneIndex)
                    (int attack)
                    (int defense)
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-down defense look-reorder monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, monsterName, attack, defense) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        if monsterName <> "Big Eye" then
            failwith $"Expected Big Eye look-reorder monster, got \"{monsterName}\""

        state <-
            Some(
                placeBigEyeMonsterWithStats
                    current
                    opponent
                    (int zoneIndex)
                    (int attack)
                    (int defense)
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    member _.``player (.*) zone (.*) already has a face-down defense look-reorder monster "(.*)"`` (playerName, zoneIndex, monsterName) =
        let current = requireState ()
        let player = parsePlayer playerName

        if monsterName <> "Big Eye" then
            failwith $"Expected Big Eye look-reorder monster, got \"{monsterName}\""

        state <-
            Some(
                placeBigEyeMonster
                    current
                    player
                    (int zoneIndex)
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``player (.*) has deck card "(.*)" registered`` (playerName, cardName) =
        let current = requireState ()
        let player = parsePlayer playerName
        let card = create cardName 100 100 1 Warrior Earth |> build
        registerCard cardName card.Data.id
        rememberCard card
        let zones = PlayerPair.get player current.Board.Zones

        state <- Some (withUpdatedZones current { zones with Hand = card.Data :: zones.Hand } player)

    [<When>]
    member _.``player (.*) attacks with "(.*)" targeting opponent "(.*)"`` (playerName, attackerName, defenderName) =
        let current = BigEyeGameStepHelpers.requirePlayerState state playerName
        let attackerCardId = attackerCardIdFromName current attackerName
        let defenderCardId = lookupCardId defenderName

        match Duel.apply current (Attack (attackerCardId, AttackTarget.Monster defenderCardId)) with
        | Ok next ->
            state <- Some (passThroughFastActionWindows next)
            applyError <- None
        | Error e -> failwith $"Expected Ok from Attack, got Error {e}"

    [<When>]
    member _.``player (.*) flips monster in zone (\d+)`` (playerName, zoneIndex) =
        let current = BigEyeGameStepHelpers.requirePlayerState state playerName

        match Duel.apply current (flipSummonForZone current (int zoneIndex)) with
        | Ok next ->
            state <- Some (passThroughFastActionWindows next)
            applyError <- None
        | Error e -> failwith $"Expected Ok from FlipSummon, got Error {e}"

    [<When>]
    member _.``player (.*) flips monster in zone (\d+) allowing for fastActions`` (playerName, zoneIndex) =
        let current = BigEyeGameStepHelpers.requirePlayerState state playerName

        match Duel.apply current (flipSummonForZone current (int zoneIndex)) with
        | Ok next ->
            state <- Some next
            applyError <- None
        | Error e -> failwith $"Expected Ok from FlipSummon, got Error {e}"

    [<When>]
    member _.``player (.*) reorders deck top to (.*)`` (playerName, deckSpec) =
        let current = BigEyeGameStepHelpers.requirePlayerState state playerName
        let pickOrder = parseQuotedCardNames deckSpec |> List.rev
        let mutable currentState = current

        for cardName in pickOrder do
            match Duel.apply currentState (SelectTarget (Target.Card (lookupCardId cardName))) with
            | Ok next -> currentState <- next
            | Error e -> failwith $"Expected Ok from SelectTarget card {cardName}, got Error {e}"

        state <- Some currentState
        applyError <- None

    /// The deck is settled again while the player still has looked-at cards to place.
    /// Card identities are preserved, so the pending continuation must resolve against this deck.
    [<When>]
    member _.``player (.*) looked cards and deck are now ordered (.*) before the reorder is finished`` (playerName, deckSpec) =
        let current = BigEyeGameStepHelpers.requirePlayerState state playerName
        let player = parsePlayer playerName
        let ordered = parseQuotedCardNames deckSpec
        state <- Some(withLookedCardsAndDeckReordered current player ordered)
        applyError <- None

    [<When>]
    member _.``player (.*) attempts to place deck card "(.*)"`` (playerName, cardName) =
        let current = BigEyeGameStepHelpers.requirePlayerState state playerName
        match Duel.apply current (SelectTarget (Target.Card (lookupCardId cardName))) with
        | Ok _ -> failwith $"Expected Error from SelectTarget card {cardName}, got Ok"
        | Error e -> applyError <- Some e

    [<When>]
    member _.``player (.*) places deck card "(.*)"`` (playerName, cardName) =
        let current = BigEyeGameStepHelpers.requirePlayerState state playerName

        match Duel.apply current (SelectTarget (Target.Card (lookupCardId cardName))) with
        | Ok next ->
            state <- Some next
            applyError <- None
        | Error e -> failwith $"Expected Ok from SelectTarget card {cardName}, got Error {e}"

    [<Then>]
    member _.``player (.*) deck top from top should be (.*)`` (playerName, deckSpec) =
        let current = requireState ()
        let player = parsePlayer playerName
        let expected = parseQuotedCardNames deckSpec
        let actual = deckTopNames current player

        if actual <> expected then
            let expectedText = System.String.Join(", ", expected)
            let actualText = System.String.Join(", ", actual)
            failwith $"Expected deck top [{expectedText}], got [{actualText}]"

    [<Then>]
    member _.``only reorder deck actions are available for player (.*)`` (playerName) =
        let current = BigEyeGameStepHelpers.requirePlayerState state playerName
        Assert.True(onlySelectTargetCardActions current)

    [<Then>]
    member _.``reorder deck actions count is (.*)`` (count) =
        Assert.Equal(int count, selectTargetCardActionCount (requireState ()))

    [<Then>]
    member _.``place deck card "(.*)" is not available for player (.*)`` (cardName, playerName) =
        let current = BigEyeGameStepHelpers.requirePlayerState state playerName
        Assert.False(hasSelectTargetCardAction current cardName)

    [<Then>]
    member _.``no pending resolution is open`` () =
        Assert.Equal(None, (requireState ()).PendingResolution)

    [<Then>]
    member _.``battle flip effect opened after damage calculation`` () =
        let current = requireState ()

        Assert.True(
            current.PendingResolution.IsSome,
            "Expected battle flip effect to open pending resolution"
        )

        match current.Board.Phase with
        | BattlePhase (BattleStep.Damage (_, DamageTiming.AfterDamageCalculation _)) -> ()
        | other ->
            failwith
                $"Flip effect should open during After Damage Calculation, not {other}"

    [<Then>]
    member _.``player (.*) zone (.*) has a face-up defense monster "(.*)"`` (playerName, zoneIndex, name) =
        let current = requireState ()
        let player = parsePlayer playerName

        match monsterZoneAt current player (int zoneIndex) with
        | Some { Position = FaceUpDefense; Card = card } ->
            match card.info with
            | CardInfo.Monster (cardName, _, _, _, _, _) -> Assert.Equal(name, cardName)
            | _ -> failwith $"Expected monster named {name} in zone {zoneIndex}"
        | other -> failwith $"Expected face-up defense monster {name} in zone {zoneIndex}, got {other}"

    [<Then>]
    member _.``player (.*) zone (.*) has a face-down defense monster "(.*)"`` (playerName, zoneIndex, name) =
        let current = requireState ()
        let player = parsePlayer playerName

        match monsterZoneAt current player (int zoneIndex) with
        | Some { Position = FaceDownDefense; Card = card } ->
            match card.info with
            | CardInfo.Monster (cardName, _, _, _, _, _) -> Assert.Equal(name, cardName)
            | _ -> failwith $"Expected monster named {name} in zone {zoneIndex}"
        | other -> failwith $"Expected face-down defense monster {name} in zone {zoneIndex}, got {other}"

    [<Then>]
    member _.``player (.*) zone (.*) is empty`` (playerName, zoneIndex) =
        let current = requireState ()
        let player = parsePlayer playerName

        match monsterZoneAt current player (int zoneIndex) with
        | None -> ()
        | Some _ -> failwith $"Expected player {player} zone {zoneIndex} to be empty"

    [<Then>]
    member _.``resolving card is "(.*)"`` (cardName) =
        let current = requireState ()
        let expectedId = lookupCardId cardName

        match currentResolvingCardId current with
        | Some cardId when cardId = expectedId -> ()
        | other -> failwith $"Expected resolving card {cardName}, got {other}"

    [<Then>]
    member _.``resolving card is none`` () =
        let current = requireState ()
        Assert.True(current.PendingResolution.IsNone)

    [<Then>]
    member _.``the action fails with InvalidPlacedOnDeckTop`` () =
        match applyError with
        | Some (InvalidSelectTarget (Target.Card _)) -> ()
        | _ -> failwith $"Expected InvalidSelectTarget Card, got {applyError}"

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up defense clown monster "(.*)"`` (zoneIndex, monsterName) =
        let current = requireState ()

        if monsterName <> "Crass Clown" then
            failwith $"Expected Crass Clown monster, got \"{monsterName}\""

        state <-
            Some(
                placeCrassClownInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpDefense
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-down defense clown monster "(.*)"`` (zoneIndex, monsterName) =
        let current = requireState ()

        if monsterName <> "Crass Clown" then
            failwith $"Expected Crass Clown monster, got \"{monsterName}\""

        state <-
            Some(
                placeCrassClownInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceDownDefense
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up attack dream clown monster "(.*)"`` (zoneIndex, monsterName) =
        let current = requireState ()

        if monsterName <> "Dream Clown" then
            failwith $"Expected Dream Clown monster, got \"{monsterName}\""

        state <-
            Some(
                placeDreamClownInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-down defense dream clown monster "(.*)"`` (zoneIndex, monsterName) =
        let current = requireState ()

        if monsterName <> "Dream Clown" then
            failwith $"Expected Dream Clown monster, got \"{monsterName}\""

        state <-
            Some(
                placeDreamClownInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceDownDefense
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-down defense clown monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, monsterName, attack, defense) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        if monsterName <> "Crass Clown" then
            failwith $"Expected Crass Clown monster, got \"{monsterName}\""

        validateCatalogMonsterStats "CrassClown" (int attack) (int defense)

        state <-
            Some(
                placeCrassClownInZone
                    current
                    opponent
                    (int zoneIndex)
                    FaceDownDefense
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-down defense dream clown monster "(.*)" with (.*) atk and (.*) def`` (zoneIndex, monsterName, attack, defense) =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        if monsterName <> "Dream Clown" then
            failwith $"Expected Dream Clown monster, got \"{monsterName}\""

        validateCatalogMonsterStats "DreamClown" (int attack) (int defense)

        state <-
            Some(
                placeDreamClownInZone
                    current
                    opponent
                    (int zoneIndex)
                    FaceDownDefense
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<When>]
    member _.``the active player selects opponent target "(.*)"`` (targetName) =
        let current = requireState ()
        let targetCardId = lookupCardId targetName

        match Duel.apply current (SelectTarget (Target.Card targetCardId)) with
        | Ok next ->
            state <- Some (passThroughFastActionWindows next)
            applyError <- None
        | Error e -> failwith $"Expected Ok from SelectTarget card {targetName}, got Error {e}"

    [<When>]
    member _.``the active player selects target "(.*)"`` (targetName) =
        let current = requireState ()
        let targetCardId = lookupCardId targetName

        match Duel.apply current (SelectTarget (Target.Card targetCardId)) with
        | Ok next ->
            state <- Some (passThroughFastActionWindows next)
            applyError <- None
        | Error e -> failwith $"Expected Ok from SelectTarget card {targetName}, got Error {e}"

    [<When>]
    member _.``the active player selects target "(.*)" allowing for fastActions`` (targetName) =
        applyActionExpectOk (SelectTarget (Target.Card (lookupCardId targetName)))

    [<When>]
    member _.``the active player attempts to select opponent target "(.*)"`` (targetName) =
        let targetCardId = lookupCardId targetName
        applyActionExpectError (SelectTarget (Target.Card targetCardId))

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-down defense man-eater bug monster "(.*)"`` (zoneIndex, monsterName) =
        let current = requireState ()

        if monsterName <> "Man-Eater Bug" then
            failwith $"Expected Man-Eater Bug monster, got \"{monsterName}\""

        state <-
            Some(
                placeManEaterBugInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceDownDefense
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-down defense man-eater bug monster "(.*)" with (.*) atk and (.*) def``
        (zoneIndex, monsterName, attack, defense)
        =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        if monsterName <> "Man-Eater Bug" then
            failwith $"Expected Man-Eater Bug monster, got \"{monsterName}\""

        validateCatalogMonsterStats "ManEaterBug" (int attack) (int defense)

        state <-
            Some(
                placeManEaterBugInZone
                    current
                    opponent
                    (int zoneIndex)
                    FaceDownDefense
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-down defense reaper of the cards monster "(.*)"`` (zoneIndex, monsterName) =
        let current = requireState ()

        if monsterName <> "Reaper of the Cards" then
            failwith $"Expected Reaper of the Cards monster, got \"{monsterName}\""

        state <-
            Some(
                placeReaperOfTheCardsInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceDownDefense
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-down defense reaper of the cards monster "(.*)" with (.*) atk and (.*) def``
        (zoneIndex, monsterName, attack, defense)
        =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        if monsterName <> "Reaper of the Cards" then
            failwith $"Expected Reaper of the Cards monster, got \"{monsterName}\""

        validateCatalogMonsterStats "ReaperOfTheCards" (int attack) (int defense)

        state <-
            Some(
                placeReaperOfTheCardsInZone
                    current
                    opponent
                    (int zoneIndex)
                    FaceDownDefense
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-down defense skelengel monster "(.*)"`` (zoneIndex, monsterName) =
        let current = requireState ()

        if monsterName <> "Skelengel" then
            failwith $"Expected Skelengel monster, got \"{monsterName}\""

        state <-
            Some(
                placeSkelengelInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceDownDefense
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``player (.*) zone (.*) already has a face-down defense skelengel monster "(.*)"``
        (playerName, zoneIndex, monsterName)
        =
        let current = requireState ()
        let player = parsePlayer playerName

        if monsterName <> "Skelengel" then
            failwith $"Expected Skelengel monster, got \"{monsterName}\""

        state <-
            Some(
                placeSkelengelInZone
                    current
                    player
                    (int zoneIndex)
                    FaceDownDefense
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``opponent zone (.*) already has a face-down defense skelengel monster "(.*)" with (.*) atk and (.*) def``
        (zoneIndex, monsterName, attack, defense)
        =
        let current = requireState ()
        let opponent = opponentOf (Duel.answeringPlayer current)

        if monsterName <> "Skelengel" then
            failwith $"Expected Skelengel monster, got \"{monsterName}\""

        validateCatalogMonsterStats "Skelengel" (int attack) (int defense)

        state <-
            Some(
                placeSkelengelInZone
                    current
                    opponent
                    (int zoneIndex)
                    FaceDownDefense
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up attack wicked worm beast monster "(.*)"`` (zoneIndex, monsterName) =
        let current = requireState ()

        if monsterName <> "The Wicked Worm Beast" then
            failwith $"Expected The Wicked Worm Beast monster, got \"{monsterName}\""

        state <-
            Some(
                placeTheWickedWormBeastInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpAttack
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-up defense wicked worm beast monster "(.*)"`` (zoneIndex, monsterName) =
        let current = requireState ()

        if monsterName <> "The Wicked Worm Beast" then
            failwith $"Expected The Wicked Worm Beast monster, got \"{monsterName}\""

        state <-
            Some(
                placeTheWickedWormBeastInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceUpDefense
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``zone (.*) already has a face-down defense wicked worm beast monster "(.*)"`` (zoneIndex, monsterName) =
        let current = requireState ()

        if monsterName <> "The Wicked Worm Beast" then
            failwith $"Expected The Wicked Worm Beast monster, got \"{monsterName}\""

        state <-
            Some(
                placeTheWickedWormBeastInZone
                    current
                    (Duel.answeringPlayer current)
                    (int zoneIndex)
                    FaceDownDefense
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Given>]
    [<When>]
    member _.``player (.*) zone (.*) already has a face-up attack wicked worm beast monster "(.*)"``
        (playerName, zoneIndex, monsterName)
        =
        let current = requireState ()
        let player = parsePlayer playerName

        if monsterName <> "The Wicked Worm Beast" then
            failwith $"Expected The Wicked Worm Beast monster, got \"{monsterName}\""

        state <-
            Some(
                placeTheWickedWormBeastInZone
                    current
                    player
                    (int zoneIndex)
                    FaceUpAttack
                    (Positive.value current.Board.TurnNumber - 1)
            )

    [<Then>]
    member _.``select target actions count is (\d+)`` (count: int) =
        Assert.Equal(count, selectTargetCardActionCount (requireState ()))

    [<Then>]
    member _.``select target "(.*)" is not available`` (targetName) =
        let current = requireState ()
        let targetCardId = lookupCardId targetName
        Assert.False(Duel.actions current |> List.contains (SelectTarget (Target.Card targetCardId)))

    [<Then>]
    member _.``the only available actions are select target "(.*)"`` (targetName) =
        let current = requireState ()
        let targetCardId = lookupCardId targetName
        Assert.Equal<Action list>([ SelectTarget (Target.Card targetCardId) ], Duel.actions current)

    [<Then>]
    member _.``select target "(.*)" is available`` (targetName) =
        let current = requireState ()
        let targetCardId = lookupCardId targetName
        Assert.True(Duel.actions current |> List.contains (SelectTarget (Target.Card targetCardId)))

    [<Then>]
    member _.``only clown target actions are available for player (.*)`` (playerName) =
        let current = BigEyeGameStepHelpers.requirePlayerState state playerName
        Assert.True(onlySelectTargetCardActions current)

    [<Then>]
    member _.``player (.*) has "(.*)" in hand`` (playerName, cardName) =
        let current = requireState ()
        let player = parsePlayer playerName
        Assert.True(playerHasCardInHand current player cardName)

    [<Then>]
    member _.``the action fails with InvalidSelectTarget`` () =
        match applyError with
        | Some (InvalidSelectTarget (Target.Card _)) -> ()
        | _ -> failwith $"Expected InvalidSelectTarget Card, got {applyError}"

    [<Then>]
    member _.``the action fails with IllegalTurnEndedTrigger`` () =
        match applyError with
        | Some (IllegalTurnEndedTrigger _) -> ()
        | _ -> failwith $"Expected IllegalTurnEndedTrigger, got {applyError}"

    [<Then>]
    member _.``player (.*) graveyard is empty`` (playerName) =
        let current = requireState ()
        let player = parsePlayer playerName
        Assert.True(List.isEmpty (PlayerPair.get player current.Board.Zones).Graveyard)

    [<Then>]
    member _.``the event history contains ([A-Za-z][A-Za-z0-9]*)`` (eventName: string) =
        let history = Duel.eventHistory (requireState ())
        Assert.True(
            history |> List.exists (eventMatchesCase eventName),
            $"Expected the event history to contain {eventName}, got: {history |> List.map eventUnionName}")

    [<Then>]
    member _.``the event history contains ([A-Za-z][A-Za-z0-9]*) (\d+) times`` (eventName: string, count: int) =
        let history = Duel.eventHistory (requireState ())
        let actual = history |> List.filter (eventMatchesCase eventName) |> List.length
        Assert.True(
            (actual = count),
            $"Expected {count} {eventName} events, got {actual}: {history |> List.map eventUnionName}")

    [<Then>]
    member _.``the event history does not contain ([A-Za-z][A-Za-z0-9]*)`` (eventName: string) =
        let history = Duel.eventHistory (requireState ())
        Assert.False(
            history |> List.exists (eventMatchesCase eventName),
            $"Expected the event history not to contain {eventName}, got: {history |> List.map eventUnionName}")

    [<Then>]
    member _.``the event history contains ([A-Za-z][A-Za-z0-9]*) after ([A-Za-z][A-Za-z0-9]*)``
        (laterEvent: string, earlierEvent: string) =
        let history = Duel.eventHistory (requireState ())
        let earlierIndices = historyIndicesMatching history (eventMatchesCase earlierEvent)
        let laterIndices = historyIndicesMatching history (eventMatchesCase laterEvent)

        match earlierIndices, laterIndices with
        | [], _ -> failwith $"Expected the event history to contain {earlierEvent}, got: {history |> List.map eventUnionName}"
        | _, [] -> failwith $"Expected the event history to contain {laterEvent}, got: {history |> List.map eventUnionName}"
        | earlier, later ->
            let earliestEarlier = List.min earlier
            Assert.True(
                later |> List.exists (fun index -> index > earliestEarlier),
                $"Expected {laterEvent} after {earlierEvent} in {history |> List.map eventUnionName}")

    [<Then>]
    member _.``the event history contains ([A-Za-z][A-Za-z0-9]*) for "([^"]*)"`` (eventName: string, cardName: string) =
        let history = Duel.eventHistory (requireState ())
        Assert.True(
            history |> List.exists (eventMatchesCaseForCard eventName cardName),
            $"Expected the event history to contain {eventName} for \"{cardName}\", got: {history |> List.map eventUnionName}")

    [<Then>]
    member _.``the event history does not contain ([A-Za-z][A-Za-z0-9]*) for "([^"]*)"`` (eventName: string, cardName: string) =
        let history = Duel.eventHistory (requireState ())
        Assert.False(
            history |> List.exists (eventMatchesCaseForCard eventName cardName),
            $"Expected the event history not to contain {eventName} for \"{cardName}\", got: {history |> List.map eventUnionName}")

    [<Then>]
    member _.``the event history contains ([A-Za-z][A-Za-z0-9]*) for "([^"]*)" following ([A-Za-z][A-Za-z0-9]*) for "([^"]*)"``
        (laterEvent: string, laterCard: string, earlierEvent: string, earlierCard: string) =
        let history = Duel.eventHistory (requireState ())
        let earlierIndices = historyIndicesMatching history (eventMatchesCaseForCard earlierEvent earlierCard)
        let laterIndices = historyIndicesMatching history (eventMatchesCaseForCard laterEvent laterCard)

        match earlierIndices, laterIndices with
        | [], _ ->
            failwith $"Expected the event history to contain {earlierEvent} for \"{earlierCard}\", got: {history |> List.map eventUnionName}"
        | _, [] ->
            failwith $"Expected the event history to contain {laterEvent} for \"{laterCard}\", got: {history |> List.map eventUnionName}"
        | earlier, later ->
            let earliestEarlier = List.min earlier
            Assert.True(
                later |> List.exists (fun index -> index > earliestEarlier),
                $"Expected {laterEvent} for \"{laterCard}\" after {earlierEvent} for \"{earlierCard}\" in {history |> List.map eventUnionName}")

    [<Then>]
    member _.``the first ([A-Za-z][A-Za-z0-9]*) for "([^"]*)" comes before the first ([A-Za-z][A-Za-z0-9]*) for "([^"]*)"``
        (earlierEvent: string, earlierCard: string, laterEvent: string, laterCard: string) =
        let history = Duel.eventHistory (requireState ())
        let earlierIndices = historyIndicesMatching history (eventMatchesCaseForCard earlierEvent earlierCard)
        let laterIndices = historyIndicesMatching history (eventMatchesCaseForCard laterEvent laterCard)

        match earlierIndices, laterIndices with
        | [], _
        | _, [] ->
            failwith $"Expected both {earlierEvent} for \"{earlierCard}\" and {laterEvent} for \"{laterCard}\" in {history |> List.map eventUnionName}"
        | earlier, later ->
            Assert.True(
                List.min earlier < List.min later,
                $"Expected the first {earlierEvent} for \"{earlierCard}\" before the first {laterEvent} for \"{laterCard}\" in {history |> List.map eventUnionName}")

    [<Given>]
    [<When>]
    member _.``player (.*) zone (.*) already has a face-down defense monster "(.*)" that destroys one (face-up|face-down|face-up or own) card when flipped``
        (playerName, zoneIndex, name, targets: string)
        =
        let current = requireState ()
        let flipDestroyer = testDestroysOneMatchingCardOnFlipMonster name (flipDestroyTargets targets)
        state <- Some (placeTestMonsterInZone current (parsePlayer playerName) (int zoneIndex) FaceDownDefense flipDestroyer)

    [<Given>]
    [<When>]
    member _.``player (.*) zone (.*) already has a face-up attack monster "(.*)" that destroys itself when another card is flipped`` (playerName, zoneIndex, name) =
        let current = requireState ()
        state <- Some (placeTestMonsterInZone current (parsePlayer playerName) (int zoneIndex) FaceUpAttack (testSelfDestructsOnAnyFlipMonster name))

    [<Given>]
    [<When>]
    member _.``player (.*) zone (.*) already has a face-up attack monster "(.*)" that destroys itself when the Battle Phase starts`` (playerName, zoneIndex, name) =
        let current = requireState ()
        state <- Some (placeTestMonsterInZone current (parsePlayer playerName) (int zoneIndex) FaceUpAttack (testSelfDestructsOnBattlePhaseStartMonster name))

    [<Given>]
    [<When>]
    member _.``player (.*) zone (.*) already has a face-up attack monster "(.*)" that flips "(.*)" face-up at turn end``
        (playerName, zoneIndex, name, targetMonsterName)
        =
        let current = requireState ()
        let card = testFlipsMonsterAtTurnEndMonster name targetMonsterName
        state <- Some (placeTestMonsterInZone current (parsePlayer playerName) (int zoneIndex) FaceUpAttack card)

    [<Given>]
    [<When>]
    member _.``player (.*) zone (.*) already has a face-up attack monster "(.*)" that destroys itself when its continuous effect is applied`` (playerName, zoneIndex, name) =
        let current = requireState ()
        state <- Some (placeTestMonsterInZone current (parsePlayer playerName) (int zoneIndex) FaceUpAttack (testSelfDestructsOnContinuousEffectMonster name))

    [<Given>]
    [<When>]
    member _.``player (.*) zone (.*) already has a face-down defense monster "(.*)" that destroys itself when its continuous effect is applied`` (playerName, zoneIndex, name) =
        let current = requireState ()
        state <- Some (placeTestMonsterInZone current (parsePlayer playerName) (int zoneIndex) FaceDownDefense (testSelfDestructsOnContinuousEffectMonster name))

    [<Given>]
    [<When>]
    member _.``player (.*) spell trap zone (.*) has face-down trap "(.*)" that destroys itself when its continuous effect is applied`` (playerName, zoneIndex, name) =
        let current = requireState ()
        let setOnTurn = Positive.value current.Board.TurnNumber - 1
        state <- Some (placeFaceDownCardInSpellTrapZone current (parsePlayer playerName) (int zoneIndex) setOnTurn (testSelfDestructsOnContinuousEffectTrap name))

    [<Given>]
    [<When>]
    member _.``player (.*) field zone has face-down field spell "(.*)" that destroys itself when its continuous effect is applied`` (playerName, name) =
        let current = requireState ()
        state <- Some (placeCardInFieldZone current (parsePlayer playerName) FaceDown (testSelfDestructsOnContinuousEffectFieldSpell name))

    [<Given>]
    [<When>]
    member _.``player (.*) field zone has face-down field spell "(.*)" that can never be activated`` (playerName, name) =
        let current = requireState ()
        state <- Some (placeCardInFieldZone current (parsePlayer playerName) FaceDown (testNeverActivatableFieldSpell name))

    [<When>]
    member _.``the active player attempts to activate "(.*)" from player (.*)'s hand`` (name, playerName) =
        let current = requireState ()
        let card = findHandCardByName current (parsePlayer playerName) name
        applyActionExpectError (Activate card.Data.id)

    [<Then>]
    member _.``the action fails with CardNotOnField`` () =
        match applyError with
        | Some (CardNotOnField _) -> ()
        | _ -> failwith $"Expected CardNotOnField, got {applyError}"

    [<Then>]
    member _.``card "(.*)" is face-up in player (.*) field zone`` (name, playerName) =
        let current = requireState ()
        let player = parsePlayer playerName

        match fieldZoneAt current player with
        | Some { Position = FaceUp; Card = card } when card.id = lookupCardId name -> ()
        | other -> failwith $"Expected {name} face-up in player {player} field zone, got {other}"
