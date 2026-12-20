namespace YugiohBot.Console

open YugiohBot.Board
open YugiohBot.Duel

module NormalSpellDemo =

    open DemoCommon

    let buildInitialState (seed: int) : DuelState =
        let blueMedicine = catalogCard "BlueMedicine"
        let shieldAndSword = catalogCard "ShieldAndSword"
        let mooyanCurry = catalogCard "MooyanCurry"
        let beaverWarrior = catalogCard "BeaverWarrior"
        let judgeMan = catalogCard "JudgeMan"
        let skullServant = catalogCard "SkullServant"
        let player1Deck = fillerDeck 37
        let player2Deck = fillerDeck 40

        let player1Hand = [ blueMedicine; shieldAndSword; mooyanCurry ]
        let player1Zones =
            emptyPlayerZones player1Deck player1Hand
            |> fun zones -> placeMonster zones 0 (makeFieldMonster beaverWarrior FaceUpAttack 0)

        let player2Zones =
            emptyPlayerZones player2Deck []
            |> fun zones -> placeMonster zones 0 (makeFieldMonster judgeMan FaceUpDefense 0)
            |> fun zones -> placeMonster zones 1 (makeFieldMonster skullServant FaceUpAttack 0)

        freshMainPhase1State seed
            player1Zones
            player2Zones
            (player1Deck @ player1Hand @ [ beaverWarrior ])
            (player2Deck @ [ judgeMan; skullServant ])

    let private printIntro (io: ConsoleIO) =
        io.WriteLine "=== Normal spell practice ==="
        io.WriteLine ""
        io.WriteLine "You are Player 1 in Main Phase 1."
        io.WriteLine ""
        io.WriteLine "Hand:"
        io.WriteLine "  • Blue Medicine — gain 400 LP"
        io.WriteLine "  • Shield & Sword — swaps printed ATK/DEF on all face-up monsters until end of turn"
        io.WriteLine "  • Mooyan Curry — choose a player to gain 200 LP"
        io.WriteLine ""
        io.WriteLine "Your field:"
        io.WriteLine "  • Zone 0: Beaver Warrior (face-up — Shield & Sword target)"
        io.WriteLine ""
        io.WriteLine "Opponent field:"
        io.WriteLine "  • Zone 0: Judge Man (face-up Defense)"
        io.WriteLine "  • Zone 1: Skull Servant (face-up Attack)"
        io.WriteLine ""
        io.WriteLine "Try Activate on each Normal spell; Mooyan Curry prompts for player 1 or 2."
        io.WriteLine "Opponent ends their turn automatically. Type a number to choose an action."
        io.WriteLine ""

    let run (io: ConsoleIO) (seed: int) : int =
        runDemo io printIntro (buildInitialState seed)
