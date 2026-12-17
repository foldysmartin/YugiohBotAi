namespace YugiohBot.Console

open YugiohBot.Board
open YugiohBot.Duel

module TrapDemo =

    open DemoCommon

    let buildInitialState (seed: int) : DuelState =
        let justDesserts1 = catalogCard "JustDesserts"
        let justDesserts2 = catalogCard "JustDesserts"
        let beaverWarrior = catalogCard "BeaverWarrior"
        let opponentTrap = catalogCard "JustDesserts"
        let judgeMan = catalogCard "JudgeMan"
        let skullServant = catalogCard "SkullServant"
        let player1Deck = fillerDeck 37
        let player2Deck = fillerDeck 40

        let player1Hand = [ justDesserts1; justDesserts2; beaverWarrior ]
        let player1Zones = emptyPlayerZones player1Deck player1Hand

        let player2Zones =
            emptyPlayerZones player2Deck []
            |> fun zones -> placeMonster zones 0 (makeFieldMonster judgeMan FaceUpAttack 0)
            |> fun zones -> placeMonster zones 1 (makeFieldMonster skullServant FaceUpAttack 0)
            // Set on turn 0 so it is legal for P2 from turn 1 onward.
            |> fun zones -> placeFaceDownSpellTrap zones 0 opponentTrap 0

        freshMainPhase1State seed
            player1Zones
            player2Zones
            (player1Deck @ player1Hand)
            (player2Deck @ [ judgeMan; skullServant; opponentTrap ])

    let private printIntro (io: ConsoleIO) =
        io.WriteLine "=== Trap practice (Just Desserts) ==="
        io.WriteLine ""
        io.WriteLine "You are Player 1 in Main Phase 1."
        io.WriteLine ""
        io.WriteLine "Hand:"
        io.WriteLine "  • 2× Just Desserts — Normal Trap (cannot activate from hand; Set first)"
        io.WriteLine "  • Beaver Warrior — Normal Summonable"
        io.WriteLine ""
        io.WriteLine "Opponent field:"
        io.WriteLine "  • Zone 0: Judge Man (face-up Attack)"
        io.WriteLine "  • Zone 1: Skull Servant (face-up Attack)"
        io.WriteLine "  • Spell/Trap 0: Just Desserts (Set — already legal to activate)"
        io.WriteLine ""
        io.WriteLine "Rules to try:"
        io.WriteLine "  • Traps cannot activate the turn they are Set (set-turn lock)."
        io.WriteLine "  • After Normal Summon / Set / Change Position, a fast-action window opens — Pass or respond."
        io.WriteLine "  • Opponent auto-activates Just Desserts when legal (summon windows and your trap chains)."
        io.WriteLine "  • Just Desserts burns 500 LP per opponent monster at resolution, then goes to GY."
        io.WriteLine "  • Chain links resolve last-in-first-out; one Pass yields priority, empty windows auto-skip."
        io.WriteLine ""
        io.WriteLine "Type a number to choose an action. Chain contents appear on the board when non-empty."
        io.WriteLine ""

    let run (io: ConsoleIO) (seed: int) : int =
        runDemoWithOpponent io printIntro (buildInitialState seed) trapResponseOpponent
