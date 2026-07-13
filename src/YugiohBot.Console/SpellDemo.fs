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

    let private makeFieldMonster (card: Card) (position: Position) (summonedOnTurn: int) : FieldMonster =
        { Card = card
          Position = position
          SummonedOnTurn = summonedOnTurn
          PositionChangedOnTurn = None
          AttackedOnTurn = None
          Modifications = [] }

    let private placeMonster (zones: PlayerZones) (zoneIndex: int) (monster: FieldMonster) : PlayerZones =
        let updated =
            zones.MonsterZones
            |> List.mapi (fun index existing -> if index = zoneIndex then Some monster else existing)

        { zones with MonsterZones = updated }

    /// Main Phase 1, Player 1's turn — hand has all practice spells; field has targets for each effect.
    let buildInitialState () : GameState =
        let blueMedicine = catalogCard "BlueMedicine"
        let shieldAndSword = catalogCard "ShieldAndSword"
        let forest = catalogCard "Forest"
        let mooyanCurry = catalogCard "MooyanCurry"
        let machineConversionFactory = catalogCard "MachineConversionFactory"
        let wasteland = catalogCard "Wasteland"
        let powerOfKaishin = catalogCard "PowerOfKaishin"
        let raiseBodyHeat = catalogCard "RaiseBodyHeat"
        let silverBowAndArrow = catalogCard "SilverBowAndArrow"
        let swordOfDarkDestruction = catalogCard "SwordOfDarkDestruction"
        let beaverWarrior = catalogCard "BeaverWarrior"
        let pendulumMachineOwn = catalogCard "PendulumMachine"
        let sevenColoredFish = catalogCard "SevenColoredFish"
        let megazowlerOwn = catalogCard "Megazowler"
        let judgeMan = catalogCard "JudgeMan"
        let killerNeedle = catalogCard "KillerNeedle"
        let pendulumMachineOpponent = catalogCard "PendulumMachine"
        let darkElf = catalogCard "DarkElf"
        let skullServant = catalogCard "SkullServant"

        let player1Zones =
            emptyPlayerZones
                (fillerDeck 31)
                [ blueMedicine
                  shieldAndSword
                  forest
                  mooyanCurry
                  machineConversionFactory
                  wasteland
                  powerOfKaishin
                  raiseBodyHeat
                  silverBowAndArrow
                  swordOfDarkDestruction ]
            |> fun zones -> placeMonster zones 0 (makeFieldMonster beaverWarrior FaceUpAttack 0)
            |> fun zones -> placeMonster zones 1 (makeFieldMonster pendulumMachineOwn FaceUpAttack 0)
            |> fun zones -> placeMonster zones 2 (makeFieldMonster sevenColoredFish FaceUpAttack 0)
            |> fun zones -> placeMonster zones 3 (makeFieldMonster megazowlerOwn FaceUpAttack 0)

        let player2Zones =
            emptyPlayerZones (fillerDeck 40) []
            |> fun zones -> placeMonster zones 0 (makeFieldMonster judgeMan FaceUpDefense 0)
            |> fun zones -> placeMonster zones 1 (makeFieldMonster killerNeedle FaceUpAttack 0)
            |> fun zones -> placeMonster zones 2 (makeFieldMonster pendulumMachineOpponent FaceUpAttack 0)
            |> fun zones -> placeMonster zones 3 (makeFieldMonster darkElf FaceUpAttack 0)
            |> fun zones -> placeMonster zones 4 (makeFieldMonster skullServant FaceUpAttack 0)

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
        io.WriteLine "=== Spell card practice ==="
        io.WriteLine ""
        io.WriteLine "You are Player 1 in Main Phase 1."
        io.WriteLine ""
        io.WriteLine "Hand:"
        io.WriteLine "  • Blue Medicine (Normal) — gain 400 LP"
        io.WriteLine "  • Shield & Sword (Normal) — swaps printed ATK/DEF on all face-up monsters until end of turn"
        io.WriteLine "  • Mooyan Curry (Normal) — choose a player to gain 200 LP"
        io.WriteLine "  • Forest (Field) — +200 ATK/DEF on Insect / Beast / Plant / Beast-Warrior"
        io.WriteLine "  • Wasteland (Field) — +200 ATK/DEF on Dinosaur / Zombie / Rock"
        io.WriteLine "  • Machine Conversion Factory (Equip) — +300 ATK/DEF on a face-up Machine"
        io.WriteLine "  • Power of Kaishin (Equip) — +300 ATK/DEF on a face-up Aqua"
        io.WriteLine "  • Raise Body Heat (Equip) — +300 ATK/DEF on a face-up Dinosaur"
        io.WriteLine "  • Silver Bow and Arrow (Equip) — +300 ATK/DEF on a face-up Fairy"
        io.WriteLine "  • Sword of Dark Destruction (Equip) — +400 ATK, −200 DEF on a face-up DARK monster"
        io.WriteLine ""
        io.WriteLine "Your field:"
        io.WriteLine "  • Zone 0: Beaver Warrior (Beast-Warrior — Forest eligible)"
        io.WriteLine "  • Zone 1: Pendulum Machine (Machine — Factory target)"
        io.WriteLine "  • Zone 2: 7 Colored Fish (Aqua — Power of Kaishin target)"
        io.WriteLine "  • Zone 3: Megazowler (Dinosaur — Wasteland and Raise Body Heat target)"
        io.WriteLine ""
        io.WriteLine "Opponent field:"
        io.WriteLine "  • Zone 0: Judge Man (Warrior — not eligible for Forest, Wasteland, or equips)"
        io.WriteLine "  • Zone 1: Killer Needle (Insect — Forest eligible)"
        io.WriteLine "  • Zone 2: Pendulum Machine (Machine — Factory target on either side)"
        io.WriteLine "  • Zone 3: Dark Elf (Fairy — Silver Bow and Arrow target)"
        io.WriteLine "  • Zone 4: Skull Servant (Zombie/DARK — Wasteland and Sword targets)"
        io.WriteLine ""
        io.WriteLine "Try:"
        io.WriteLine "  • Activate Blue Medicine or Mooyan Curry (Mooyan prompts for player 1 or 2)"
        io.WriteLine "  • Set / Activate Forest or Wasteland — watch eligible monsters gain +200 ATK/DEF"
        io.WriteLine "  • Activate equip spells — pick a valid target, then check buffed stats"
        io.WriteLine "  • Enter Battle Phase after buffs to see damage use effective ATK"
        io.WriteLine ""
        io.WriteLine "Opponent ends their turn automatically. Type a number to choose an action."
        io.WriteLine ""

    /// Ends the turn quickly so you stay in control of the practice duel.
    let passiveOpponent : Player =
        fun _ legal ->
            legal
            |> List.tryPick (function
                | ChangePhase EndPhase -> Some (ChangePhase EndPhase)
                | ChangePhase MainPhase2 -> Some (ChangePhase MainPhase2)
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
