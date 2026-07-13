namespace YugiohBot.CardEffects

module internal Cards =

    open YugiohBot.Duel

    let monsterCard name attack defense level (monsterType: MonsterType) (attribute: Attribute) : Card =
        let resolveFlip = fun _ -> Ok (ActionResolution.Resolved [])

        YugiohBot.CardEffects.CardSelfRef.build (fun self ->
            {
                id = System.Guid.NewGuid()
                info = CardInfo.Monster (name, attack, defense, level, monsterType, attribute)
                canNormalSummon = fun state -> Summon.canNormalSummon state (self ())
                canNormalSet = fun state -> Summon.canNormalSet state (self ())
                canFlipSummon = fun state -> Position.canFlipSummon state (self ())
                canChangePosition = fun state -> Position.canChangePosition state (self ())
                canAttack = fun state -> AttackEligibility.canAttack state (self ())
                canActivate = fun _ -> false
                canSetSpellTrap = fun _ -> false
                normalSummon = fun state -> Summon.declareNormalSummon state (self ())
                normalSet = fun state -> Summon.declareNormalSet state (self ())
                flipSummon = fun state -> Position.validateFlipSummon state (self ())
                changePosition = fun state -> Position.validateChangePosition state (self ())
                resolveFlip = resolveFlip
                resolveChangeToAttack = fun _ -> Ok (ActionResolution.Resolved [])
                resolveChangeToDefense = fun _ -> Ok (ActionResolution.Resolved [])
                activate = fun _ -> Error (NotASpell (self ()).id)
                onDestroyed = fun _ -> ActionResolution.Resolved []
                onTributed = fun _ -> ActionResolution.Resolved []
                continuousEffect = fun _ _ -> ActionResolution.Resolved []
            }
        )
