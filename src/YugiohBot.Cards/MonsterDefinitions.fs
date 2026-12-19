namespace YugiohBot.Cards

module internal MonsterDefinitions =

    open YugiohBot.CardEffects
    open YugiohBot.CardEffects.Filters
    open YugiohBot.CardEffects.Monster
    open YugiohBot.CardEffects.Targeting
    open YugiohBot.Board
    open YugiohBot.Duel
    let vanilla (definition: CardDefinition) : Card =
        match definition with
        | CardDefinition.Monster monster ->
            create
                monster.Name
                monster.Level
                monster.Attack
                monster.Defense
                monster.MonsterType
                monster.Attribute
            |> build
        | CardDefinition.Spell _
        | CardDefinition.Trap _ -> failwith "Expected monster definition for vanilla"

    let bladefly () =
        create "Bladefly" 2 600 350 Insect Wind
        |> withBuff (hasAttribute Wind) (IncreaseAttack 500)
        |> withBuff (hasAttribute Earth) (DecreaseAttack 400)
        |> build

    let bigEye () =
        create "Big Eye" 4 1200 1000 Fiend Dark
        |> withFlip (lookReorder 5)
        |> build

    let crassClown () =
        create "Crass Clown" 4 1350 1400 Fiend Dark
        |> withChangeToAttack (returnOneMatching opponentMonster)
        |> build

    let dreamClown () =
        create "Dream Clown" 3 1200 900 Warrior Earth
        |> withChangeToDefense (destroyOneMatching None opponentMonster)
        |> build

    /// A battle-flipped Man-Eater Bug that loses the battle cannot target itself (house rule).
    let private selfDestroyedByBattle = Field.allOf [ self; destroyedByBattle ]

    let manEaterBug () =
        create "Man-Eater Bug" 2 450 600 Insect Earth
        |> withFlip (destroyOneMatching None (monster |> Field.excluding selfDestroyedByBattle))
        |> build

    let reaperOfTheCards () =
        create "Reaper of the Cards" 5 1380 1930 Fiend Dark
        |> withFlip (
            destroyOneMatching
                (Some Field.isTrap)
                (Field.anyOf [
                    Field.allOf [ Field.faceUp; Field.isTrap; Field.inSpellTrapZone ]
                    Field.allOf [ Field.faceDown; Field.inSpellTrapZone ]
                ]))
        |> build

    let skelengel () =
        create "Skelengel" 2 900 400 Fairy Light
        |> withFlip (drawForController 1)
        |> build

    let theWickedWormBeast () =
        create "The Wicked Worm Beast" 3 1400 700 Beast Earth
        |> withTrigger OnEnterEndPhase (
            returnAllMatching (Field.allOf [ self; Field.faceUp; Field.controlledByActivePlayer ]))
        |> build

    let cocoonOfEvolution () =
        create "Cocoon of Evolution" 3 0 2000 Insect Earth
        |> withHandEquipTo (
            allOf [
                hasName "Petit Moth"
                faceUp
                controlledByActivePlayer
                hasNoEquip (equipHasName "Cocoon of Evolution")
            ])
        |> withOriginalAttackDefenseWhileEquipped
        |> build

    let private cocoonEquipTurnsFilter (minimumTurns: int) =
        allOf [
            hasName "Petit Moth"
            faceUp
            controlledByActivePlayer
            hasEquip (
                Equip.allOf [
                    equipHasName "Cocoon of Evolution"
                    turnsSinceActivatedAtLeast minimumTurns
                ])
        ]

    let larvaeMoth () =
        create "Larvae Moth" 2 500 400 Insect Earth
        |> withCannotNormalSummonOrSet
        |> withSpecialSummonByTributing (cocoonEquipTurnsFilter 2)
        |> build

    let greatMoth () =
        create "Great Moth" 8 2600 2500 Insect Earth
        |> withCannotNormalSummonOrSet
        |> withSpecialSummonByTributing (cocoonEquipTurnsFilter 4)
        |> build

    let perfectlyUltimateGreatMoth () =
        create "Perfectly Ultimate Great Moth" 8 3500 3000 Insect Earth
        |> withCannotNormalSummonOrSet
        |> withSpecialSummonByTributing (cocoonEquipTurnsFilter 6)
        |> build
