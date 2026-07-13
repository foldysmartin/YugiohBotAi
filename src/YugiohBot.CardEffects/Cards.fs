namespace YugiohBot.CardEffects

module internal Cards =

    open YugiohBot.Duel

    let monsterCard name attack defense level (monsterType: MonsterType) (attribute: Attribute) : Card =
        let resolveFlip = fun _ -> Ok (ActionResolution.Resolved [])

        let cardRef = ref Unchecked.defaultof<Card>

        cardRef :=
            {
                id = System.Guid.NewGuid()
                info = CardInfo.Monster (name, attack, defense, level, monsterType, attribute)
                canNormalSummon = fun state -> Summon.canNormalSummon state !cardRef
                canNormalSet = fun state -> Summon.canNormalSet state !cardRef
                canFlipSummon = fun state -> Position.canFlipSummon state !cardRef
                canChangePosition = fun state -> Position.canChangePosition state !cardRef
                canAttack = fun state -> AttackEligibility.canAttack state !cardRef
                canActivate = fun _ -> false
                canSetSpellTrap = fun _ -> false
                normalSummon = fun state -> Summon.declareNormalSummon state !cardRef
                normalSet = fun state -> Summon.declareNormalSet state !cardRef
                flipSummon = fun state -> Position.validateFlipSummon state !cardRef
                changePosition = fun state -> Position.validateChangePosition state !cardRef
                resolveFlip = resolveFlip
                resolveChangeToAttack = fun _ -> Ok (ActionResolution.Resolved [])
                resolveChangeToDefense = fun _ -> Ok (ActionResolution.Resolved [])
                activate = fun _ -> Error (NotASpell (!cardRef).id)
                onDestroyed = fun _ -> ActionResolution.Resolved []
                onTributed = fun _ -> ActionResolution.Resolved []
                continuousEffect = fun _ _ -> ActionResolution.Resolved []
            }

        !cardRef
