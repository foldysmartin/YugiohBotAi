namespace YugiohBot.Console

open YugiohBot.Cards
open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.GameLoop

module DemoCommon =

    let catalogCard (key: string) : Card =
        Cards.all
        |> List.find (fun definition -> CardDefinition.key definition = key)
        |> Cards.instantiate

    let fillerDeck (count: int) : Card list =
        List.init count (fun _ -> catalogCard "SkullServant")

    let emptyPlayerZones (deck: Card list) (hand: Card list) : PlayerZones =
        { Deck = deck
          Hand = hand
          MonsterZones = List.init 5 (fun _ -> None)
          SpellTrapZones = List.init 5 (fun _ -> None)
          FieldZone = None
          Graveyard = []
          NormalSummonOnTurn = None }

    let makeFieldMonster (card: Card) (position: Position) (summonedOnTurn: int) : FieldMonster =
        { Card = card
          Position = position
          SummonedOnTurn = summonedOnTurn
          PositionChangedOnTurn = None
          AttackedOnTurn = None
          Modifications = [] }

    let placeMonster (zones: PlayerZones) (zoneIndex: int) (monster: FieldMonster) : PlayerZones =
        let updated =
            zones.MonsterZones
            |> List.mapi (fun index existing -> if index = zoneIndex then Some monster else existing)

        { zones with MonsterZones = updated }

    let placeFaceDownSpellTrap
        (zones: PlayerZones)
        (zoneIndex: int)
        (card: Card)
        (setOnTurn: int)
        : PlayerZones =
        let fieldSpellTrap = {
            Card = card
            Position = FaceDown
            SetOnTurn = Some setOnTurn
            EquippedTo = None
            ActivatedOnTurn = None
        }

        let updated =
            zones.SpellTrapZones
            |> List.mapi (fun index existing -> if index = zoneIndex then Some fieldSpellTrap else existing)

        { zones with SpellTrapZones = updated }

    /// Ends the turn quickly so you stay in control of the practice duel.
    let passiveOpponent : Player =
        fun _ legal ->
            legal
            |> List.tryPick (function
                | Pass -> Some Pass
                | ChangePhase EndPhase -> Some (ChangePhase EndPhase)
                | ChangePhase MainPhase2 -> Some (ChangePhase MainPhase2)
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
                    | ChangePhase EndPhase -> Some (ChangePhase EndPhase)
                    | ChangePhase MainPhase2 -> Some (ChangePhase MainPhase2)
                    | _ -> None))
            |> Option.defaultValue legal.[0]

    let freshMainPhase1State (player1Zones: PlayerZones) (player2Zones: PlayerZones) : DuelState =
        let zones = Map.ofList [ Player1, player1Zones; Player2, player2Zones ]
        let lifePoints = Map.ofList [ Player1, 8000; Player2, 8000 ]

        let board =
            Board.create
                Player1
                1
                MainPhase1
                (CardDataProjection.ofZones zones)
                lifePoints

        DuelStateAccess.createInitial board zones Player1 []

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
        io.WriteLine $"Your LP: {finalState.Board.LifePoints.[Player1]} | Opponent LP: {finalState.Board.LifePoints.[Player2]}"

        match finalState.Board.GameOver with
        | Some _ -> 0
        | None -> 1

    let runDemo (io: ConsoleIO) (printIntro: ConsoleIO -> unit) (initialState: DuelState) : int =
        runDemoWithOpponent io printIntro initialState passiveOpponent
