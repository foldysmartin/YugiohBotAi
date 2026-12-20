namespace YugiohBot.Console

open YugiohBot.Board
open YugiohBot.Duel

module FieldSpellDemo =

    open DemoCommon

    let buildInitialState (seed: int) : DuelState =
        let forest = catalogCard "Forest"
        let wasteland = catalogCard "Wasteland"
        let beaverWarrior = catalogCard "BeaverWarrior"
        let megazowlerOwn = catalogCard "Megazowler"
        let judgeMan = catalogCard "JudgeMan"
        let killerNeedle = catalogCard "KillerNeedle"
        let skullServant = catalogCard "SkullServant"
        let player1Deck = fillerDeck 38
        let player2Deck = fillerDeck 40

        let player1Hand = [ forest; wasteland ]
        let player1Zones =
            emptyPlayerZones player1Deck player1Hand
            |> fun zones -> placeMonster zones 0 (makeFieldMonster beaverWarrior FaceUpAttack 0)
            |> fun zones -> placeMonster zones 1 (makeFieldMonster megazowlerOwn FaceUpAttack 0)

        let player2Zones =
            emptyPlayerZones player2Deck []
            |> fun zones -> placeMonster zones 0 (makeFieldMonster judgeMan FaceUpDefense 0)
            |> fun zones -> placeMonster zones 1 (makeFieldMonster killerNeedle FaceUpAttack 0)
            |> fun zones -> placeMonster zones 2 (makeFieldMonster skullServant FaceUpAttack 0)

        freshMainPhase1State seed
            player1Zones
            player2Zones
            (player1Deck @ player1Hand @ [ beaverWarrior; megazowlerOwn ])
            (player2Deck @ [ judgeMan; killerNeedle; skullServant ])

    let private printIntro (io: ConsoleIO) =
        io.WriteLine "=== Field spell practice ==="
        io.WriteLine ""
        io.WriteLine "You are Player 1 in Main Phase 1."
        io.WriteLine ""
        io.WriteLine "Hand:"
        io.WriteLine "  • Forest — +200 ATK/DEF on Insect / Beast / Plant / Beast-Warrior"
        io.WriteLine "  • Wasteland — +200 ATK/DEF on Dinosaur / Zombie / Rock"
        io.WriteLine ""
        io.WriteLine "Your field:"
        io.WriteLine "  • Zone 0: Beaver Warrior (Beast-Warrior — Forest eligible)"
        io.WriteLine "  • Zone 1: Megazowler (Dinosaur — Wasteland eligible)"
        io.WriteLine ""
        io.WriteLine "Opponent field:"
        io.WriteLine "  • Zone 0: Judge Man (Warrior — not eligible for either Field)"
        io.WriteLine "  • Zone 1: Killer Needle (Insect — Forest eligible)"
        io.WriteLine "  • Zone 2: Skull Servant (Zombie — Wasteland eligible)"
        io.WriteLine ""
        io.WriteLine "Try Set / Activate Forest or Wasteland — watch eligible monsters gain +200 ATK/DEF."
        io.WriteLine "Opponent ends their turn automatically. Type a number to choose an action."
        io.WriteLine ""

    let run (io: ConsoleIO) (seed: int) : int =
        runDemo io printIntro (buildInitialState seed)
