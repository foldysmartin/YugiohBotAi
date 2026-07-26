namespace YugiohBot.CardEffects

open YugiohBot.Board

open YugiohBot.Duel
module internal TrapBuilderImpl =

    [<NoEquality; NoComparison>]
    type Draft = {
        name: string
        applyBehaviours: (Card -> Card) list
    }

    let normal name : Draft =
        {
            name = name
            applyBehaviours = []
        }

    let damagePerOpponentMonster (damagePerMonster: int) (draft: Draft) : Draft =
        { draft with
            applyBehaviours =
                draft.applyBehaviours @ [ TrapDraftNormalImpl.damagePerOpponentMonsterLayer damagePerMonster ] }

    let build (draft: Draft) : Card =
        let baseCard =
            TrapCards.normalTrapCard draft.name TrapCards.defaultTriggerEffect TrapCards.noContinuousEffect

        List.fold (|>) baseCard draft.applyBehaviours
