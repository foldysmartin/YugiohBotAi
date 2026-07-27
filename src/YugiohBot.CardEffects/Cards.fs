namespace YugiohBot.CardEffects

module internal Cards =

    open YugiohBot.Board

    open YugiohBot.Duel
    let monsterCard name attack defense level (monsterType: MonsterType) (attribute: Attribute) : Card =
        YugiohBot.CardEffects.CardSelfRef.build (fun self ->
            {
                Data =
                    {
                        id = System.Guid.NewGuid()
                        info = CardInfo.Monster (name, attack, defense, level, monsterType, attribute)
                    }
                Effects =
                    {
                        canNormalSummon = fun state -> Summon.canNormalSummon state (self ())
                        canSet = fun state -> Summon.canNormalSet state (self ())
                        canAttack = fun state -> AttackEligibility.canAttack state (self ())
                        canActivate = fun _ -> false
                        canSpecialSummon = fun _ -> false
                        specialSummonTributes = fun _ -> []
                        triggerEffect = fun _ _ -> ActionResolution.Resolvable (fun _ -> [])
                        continuousEffect = fun _ -> ActionResolution.Resolvable (fun _ -> [])
                    }
            }
        )
