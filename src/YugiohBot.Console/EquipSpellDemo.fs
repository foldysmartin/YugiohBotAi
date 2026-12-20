namespace YugiohBot.Console

open YugiohBot.Board
open YugiohBot.Duel

module EquipSpellDemo =

    open DemoCommon

    let buildInitialState (seed: int) : DuelState =
        let machineConversionFactory = catalogCard "MachineConversionFactory"
        let powerOfKaishin = catalogCard "PowerOfKaishin"
        let raiseBodyHeat = catalogCard "RaiseBodyHeat"
        let silverBowAndArrow = catalogCard "SilverBowAndArrow"
        let swordOfDarkDestruction = catalogCard "SwordOfDarkDestruction"
        let pendulumMachineOwn = catalogCard "PendulumMachine"
        let sevenColoredFish = catalogCard "SevenColoredFish"
        let megazowlerOwn = catalogCard "Megazowler"
        let judgeMan = catalogCard "JudgeMan"
        let pendulumMachineOpponent = catalogCard "PendulumMachine"
        let darkElf = catalogCard "DarkElf"
        let skullServant = catalogCard "SkullServant"
        let player1Deck = fillerDeck 35
        let player2Deck = fillerDeck 40

        let player1Hand =
            [ machineConversionFactory
              powerOfKaishin
              raiseBodyHeat
              silverBowAndArrow
              swordOfDarkDestruction ]

        let player1Zones =
            emptyPlayerZones player1Deck player1Hand
            |> fun zones -> placeMonster zones 0 (makeFieldMonster pendulumMachineOwn FaceUpAttack 0)
            |> fun zones -> placeMonster zones 1 (makeFieldMonster sevenColoredFish FaceUpAttack 0)
            |> fun zones -> placeMonster zones 2 (makeFieldMonster megazowlerOwn FaceUpAttack 0)

        let player2Zones =
            emptyPlayerZones player2Deck []
            |> fun zones -> placeMonster zones 0 (makeFieldMonster judgeMan FaceUpDefense 0)
            |> fun zones -> placeMonster zones 1 (makeFieldMonster pendulumMachineOpponent FaceUpAttack 0)
            |> fun zones -> placeMonster zones 2 (makeFieldMonster darkElf FaceUpAttack 0)
            |> fun zones -> placeMonster zones 3 (makeFieldMonster skullServant FaceUpAttack 0)

        freshMainPhase1State seed
            player1Zones
            player2Zones
            (player1Deck @ player1Hand @ [ pendulumMachineOwn; sevenColoredFish; megazowlerOwn ])
            (player2Deck @ [ judgeMan; pendulumMachineOpponent; darkElf; skullServant ])

    let private printIntro (io: ConsoleIO) =
        io.WriteLine "=== Equip spell practice ==="
        io.WriteLine ""
        io.WriteLine "You are Player 1 in Main Phase 1."
        io.WriteLine ""
        io.WriteLine "Hand:"
        io.WriteLine "  • Machine Conversion Factory — +300 ATK/DEF on a face-up Machine"
        io.WriteLine "  • Power of Kaishin — +300 ATK/DEF on a face-up Aqua"
        io.WriteLine "  • Raise Body Heat — +300 ATK/DEF on a face-up Dinosaur"
        io.WriteLine "  • Silver Bow and Arrow — +300 ATK/DEF on a face-up Fairy"
        io.WriteLine "  • Sword of Dark Destruction — +400 ATK, −200 DEF on a face-up DARK monster"
        io.WriteLine ""
        io.WriteLine "Your field:"
        io.WriteLine "  • Zone 0: Pendulum Machine (Machine — Factory target)"
        io.WriteLine "  • Zone 1: 7 Colored Fish (Aqua — Power of Kaishin target)"
        io.WriteLine "  • Zone 2: Megazowler (Dinosaur — Raise Body Heat target)"
        io.WriteLine ""
        io.WriteLine "Opponent field:"
        io.WriteLine "  • Zone 0: Judge Man (Warrior — not an equip target here)"
        io.WriteLine "  • Zone 1: Pendulum Machine (Machine — Factory target on either side)"
        io.WriteLine "  • Zone 2: Dark Elf (Fairy/DARK — Silver Bow and Sword targets)"
        io.WriteLine "  • Zone 3: Skull Servant (Zombie/DARK — Sword target)"
        io.WriteLine ""
        io.WriteLine "Try Activate equip spells — pick a valid target, then check buffed stats."
        io.WriteLine "Opponent ends their turn automatically. Type a number to choose an action."
        io.WriteLine ""

    let run (io: ConsoleIO) (seed: int) : int =
        runDemo io printIntro (buildInitialState seed)
