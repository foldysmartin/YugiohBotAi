namespace YugiohBot.Console

open YugiohBot.Cards
open YugiohBot.Board
open YugiohBot.ValueObjects
open YugiohBot.Duel
open YugiohBot.GameLoop

module DemoCommon =

    let catalogCard (key: string) : Card =
        Cards.all
        |> List.find (fun definition -> CardDefinition.key definition = key)
        |> Cards.instantiate

    let fillerDeck (count: int) : Card list =
        List.init count (fun _ -> catalogCard "SkullServant")

    let private ofCard (card: Card) : CardData = card.Data

    let emptyPlayerZones (deck: Card list) (hand: Card list) : Board.PlayerZones =
        { Deck = List.map ofCard deck
          Hand = List.map ofCard hand
          MonsterZones = ZoneRow.empty
          SpellTrapZones = ZoneRow.empty
          FieldZone = None
          Graveyard = []
          NormalSummonOnTurn = None }

    let makeFieldMonster (card: Card) (position: Position) (summonedOnTurn: int) : Board.FieldMonster =
        { Card = ofCard card
          Position = position
          SummonedOnTurn = summonedOnTurn
          PositionChangedOnTurn = None
          AttackedOnTurn = None
          Modifications = [] }

    let private placeInRow (zoneIndex: int) (occupant: 'T) (row: ZoneRow<'T>) : ZoneRow<'T> =
        match ZoneRow.updateAt zoneIndex (Some occupant) row with
        | Ok updated -> updated
        | Error error -> failwithf "Demo scenario uses an invalid zone index %d: %A" zoneIndex error

    let placeMonster (zones: Board.PlayerZones) (zoneIndex: int) (monster: Board.FieldMonster) : Board.PlayerZones =
        { zones with MonsterZones = placeInRow zoneIndex monster zones.MonsterZones }

    let placeFaceDownSpellTrap
        (zones: Board.PlayerZones)
        (zoneIndex: int)
        (card: Card)
        (setOnTurn: int)
        : Board.PlayerZones =
        let fieldSpellTrap: Board.FieldSpellTrap = {
            Card = ofCard card
            Position = FaceDown
            SetOnTurn = Some setOnTurn
            EquippedTo = None
            ActivatedOnTurn = None
        }

        { zones with SpellTrapZones = placeInRow zoneIndex fieldSpellTrap zones.SpellTrapZones }

    /// Ends the turn quickly so you stay in control of the practice duel.
    let passiveOpponent : Player =
        fun _ legal ->
            legal
            |> List.tryPick (function
                | Pass -> Some Pass
                | EnterEndPhase -> Some (EnterEndPhase)
                | EnterMainPhase2 -> Some (EnterMainPhase2)
                | _ -> None)
            |> Option.defaultValue legal.[0]

    /// Prefer activating a legal trap when available; otherwise behave like <c>passiveOpponent</c>.
    let trapResponseOpponent : Player =
        fun _ legal ->
            legal
            |> List.tryFind (function
                | Activate _ -> true
                | _ -> false)
            |> Option.orElseWith (fun () ->
                legal
                |> List.tryPick (function
                    | Pass -> Some Pass
                    | EnterEndPhase -> Some (EnterEndPhase)
                    | EnterMainPhase2 -> Some (EnterMainPhase2)
                    | _ -> None))
            |> Option.defaultValue legal.[0]

    let freshMainPhase1State
        (seed: int)
        (player1Zones: Board.PlayerZones)
        (player2Zones: Board.PlayerZones)
        (player1Cards: Card list)
        (player2Cards: Card list)
        : DuelState =
        let zones: PlayerPair<Board.PlayerZones> = { Player1 = player1Zones; Player2 = player2Zones }
        let lifePoints: PlayerPair<int> = { Player1 = 8000; Player2 = 8000 }

        let board =
            Board.create
                Player1
                Positive.one
                MainPhase1
                zones
                lifePoints

        let skeleton: DuelState = {
            Board = board
            RecentEvents = []
            AnsweringPlayer = Player1
            PendingResolution = None
            Chain = Chain.Empty
            Effects = Map.empty
        }

        match Duel.createOnGoingGame (System.Random seed) player1Cards player2Cards skeleton with
        | Ok state -> state
        | Error error -> failwith $"Demo setup failed: {error}"

    let runDemoWithOpponent
        (io: ConsoleIO)
        (printIntro: ConsoleIO -> unit)
        (initialState: DuelState)
        (opponent: Player)
        : int =
        printIntro io

        let humanPlayer = ConsolePlayer.create io Player1

        let finalState, winner, reason =
            GameLoop.runDuel
                (function
                | Player1 -> humanPlayer
                | Player2 -> opponent)
                initialState

        io.WriteLine ""
        io.WriteLine $"Duel ended. Winner: {winner}. Reason: {reason}."
        io.WriteLine $"Your LP: {PlayerPair.get Player1 finalState.Board.LifePoints} | Opponent LP: {PlayerPair.get Player2 finalState.Board.LifePoints}"

        match finalState.Board.GameOver with
        | Some _ -> 0
        | None -> 1

    let runDemo (io: ConsoleIO) (printIntro: ConsoleIO -> unit) (initialState: DuelState) : int =
        runDemoWithOpponent io printIntro initialState passiveOpponent
