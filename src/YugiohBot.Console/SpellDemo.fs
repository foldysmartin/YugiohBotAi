namespace YugiohBot.Console

open YugiohBot.Cards
open YugiohBot.Duel
open YugiohBot.GameLoop

module SpellDemo =

    let private catalogCard (key: string) : Card =
        Cards.all
        |> List.find (fun definition -> CardDefinition.key definition = key)
        |> Cards.instantiate

    let private fillerDeck (count: int) : Card list =
        List.init count (fun _ -> catalogCard "SkullServant")

    let private emptyPlayerZones (deck: Card list) (hand: Card list) : PlayerZones =
        { Deck = deck
          Hand = hand
          MonsterZones = List.init 5 (fun _ -> None)
          SpellTrapZones = List.init 5 (fun _ -> None)
          FieldZone = None
          Graveyard = []
          NormalSummonOnTurn = None }

    let private makeFieldMonster (card: Card) (position: Position) (turn: int) : FieldMonster =
        { Card = card
          Position = position
          SummonedOnTurn = turn
          PositionChangedOnTurn = None
          AttackedOnTurn = None
          AttackModifier = 0
          DefenseModifier = 0 }

    let private placeMonster (zones: PlayerZones) (zoneIndex: int) (monster: FieldMonster) : PlayerZones =
        let updated =
            zones.MonsterZones
            |> List.mapi (fun index existing -> if index = zoneIndex then Some monster else existing)

        { zones with MonsterZones = updated }

    /// Main Phase 1, Player 1's turn — hand has Blue Medicine and Forest; field has eligible and ineligible monsters.
    let buildInitialState () : GameState =
        let blueMedicine = catalogCard "BlueMedicine"
        let forest = catalogCard "Forest"
        let beaverWarrior = catalogCard "BeaverWarrior"
        let judgeMan = catalogCard "JudgeMan"
        let killerNeedle = catalogCard "KillerNeedle"

        let player1Zones =
            emptyPlayerZones (fillerDeck 37) [ blueMedicine; forest ]
            |> fun zones -> placeMonster zones 0 (makeFieldMonster beaverWarrior FaceUpAttack 1)

        let player2Zones =
            emptyPlayerZones (fillerDeck 40) []
            |> fun zones -> placeMonster zones 0 (makeFieldMonster judgeMan FaceUpDefense 1)
            |> fun zones -> placeMonster zones 1 (makeFieldMonster killerNeedle FaceUpAttack 1)

        {
            PlayerTurn = Player1
            ActivePlayer = Player1
            TurnNumber = 1
            Phase = MainPhase1
            Zones = Map.ofList [ Player1, player1Zones; Player2, player2Zones ]
            LifePoints = Map.ofList [ Player1, 8000; Player2, 8000 ]
            GameOver = None
            PendingResolution = None
            AdditionalVisibility = None
        }

    let private printIntro (io: ConsoleIO) =
        io.WriteLine "=== Spell card practice (Blue Medicine & Forest) ==="
        io.WriteLine ""
        io.WriteLine "You are Player 1 in Main Phase 1."
        io.WriteLine ""
        io.WriteLine "Hand: Blue Medicine (Normal Spell), Forest (Field Spell)"
        io.WriteLine "Your field: Beaver Warrior zone 0 (Beast-Warrior — Forest eligible)"
        io.WriteLine "Opponent: Judge Man zone 0 (Warrior — not eligible), Killer Needle zone 1 (Insect — eligible)"
        io.WriteLine ""
        io.WriteLine "Try:"
        io.WriteLine "  • Activate Blue Medicine — gain 400 LP, card goes to graveyard"
        io.WriteLine "  • Set / Activate Forest — +200 ATK/DEF on eligible monsters (watch effective stats)"
        io.WriteLine "  • Enter Battle Phase after Forest to see buffed damage"
        io.WriteLine ""
        io.WriteLine "Opponent ends their turn automatically. Type a number to choose an action."
        io.WriteLine ""

    /// Ends the turn quickly so you stay in control of the practice duel.
    let passiveOpponent : Player =
        fun _ legal ->
            legal
            |> List.tryPick (function
                | EnterEndPhase -> Some EnterEndPhase
                | EnterMainPhase2 -> Some EnterMainPhase2
                | _ -> None)
            |> Option.defaultValue legal.[0]

    let run (io: ConsoleIO) : int =
        printIntro io

        let humanPlayer = ConsolePlayer.create io Player1
        let initialState = buildInitialState ()

        let finalState, winner, reason =
            GameLoop.runDuel
                (function
                | Player1 -> humanPlayer
                | Player2 -> passiveOpponent)
                initialState

        io.WriteLine ""
        io.WriteLine $"Duel ended. Winner: {winner}. Reason: {reason}."
        io.WriteLine $"Your LP: {finalState.LifePoints.[Player1]} | Opponent LP: {finalState.LifePoints.[Player2]}"

        match finalState.GameOver with
        | Some _ -> 0
        | None -> 1
