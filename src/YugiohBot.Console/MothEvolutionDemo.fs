namespace YugiohBot.Console

open YugiohBot.Board
open YugiohBot.Duel

module MothEvolutionDemo =

    open DemoCommon

    let buildInitialState (seed: int) : DuelState =
        let petitMoth = catalogCard "PetitMoth"
        let cocoonOfEvolution = catalogCard "CocoonOfEvolution"
        let larvaeMoth = catalogCard "LarvaeMoth"
        let greatMoth = catalogCard "GreatMoth"
        let perfectlyUltimateGreatMoth = catalogCard "PerfectlyUltimateGreatMoth"
        let player1Deck = fillerDeck 36
        let player2Deck = fillerDeck 40

        let player1Hand =
            [ cocoonOfEvolution
              larvaeMoth
              greatMoth
              perfectlyUltimateGreatMoth ]

        let player1Zones =
            emptyPlayerZones player1Deck player1Hand
            |> fun zones -> placeMonster zones 0 (makeFieldMonster petitMoth FaceUpAttack 0)

        let player2Zones = emptyPlayerZones player2Deck []

        freshMainPhase1State seed
            player1Zones
            player2Zones
            (player1Deck @ player1Hand @ [ petitMoth ])
            player2Deck

    let private printIntro (io: ConsoleIO) =
        io.WriteLine "=== Moth evolution practice ==="
        io.WriteLine ""
        io.WriteLine "You are Player 1 in Main Phase 1 (Turn 1)."
        io.WriteLine ""
        io.WriteLine "Your field:"
        io.WriteLine "  • Zone 0: Petit Moth (face-up Attack)"
        io.WriteLine ""
        io.WriteLine "Hand:"
        io.WriteLine "  • Cocoon of Evolution — Activate from hand to equip Petit Moth (occupies a Spell/Trap Zone)"
        io.WriteLine "  • Larvae Moth — Special Summon by tributing Cocoon'd Petit Moth (your-turn count ≥ 2)"
        io.WriteLine "  • Great Moth — same, when count ≥ 4"
        io.WriteLine "  • Perfectly Ultimate Great Moth — same, when count ≥ 6"
        io.WriteLine ""
        io.WriteLine "Rule B (your-turn count):"
        io.WriteLine "  • Equip/activate turn counts as 0 — Special Summon is not legal yet."
        io.WriteLine "  • Each of your later turns increments the count by 1."
        io.WriteLine "  • Opponent turns do not increment the count."
        io.WriteLine ""
        io.WriteLine "Try:"
        io.WriteLine "  1. Activate Cocoon → choose Spell/Trap zone → equip Petit Moth (original becomes 0/2000)"
        io.WriteLine "  2. End Phase / pass turns until your count reaches 2, 4, or 6"
        io.WriteLine "  3. Special Summon → tribute Petit Moth → choose Face-Up Attack or Defense → choose zone"
        io.WriteLine ""
        io.WriteLine "Evolution moths cannot Normal Summon or Set."
        io.WriteLine "Opponent ends their turn automatically. Type a number to choose an action."
        io.WriteLine ""

    let run (io: ConsoleIO) (seed: int) : int =
        runDemo io printIntro (buildInitialState seed)
