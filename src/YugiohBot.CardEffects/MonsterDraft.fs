namespace YugiohBot.CardEffects

open YugiohBot.Duel

[<NoEquality; NoComparison>]
type MonsterDraft = {
    name: string
    level: int
    atk: int
    def: int
    monsterType: MonsterType
    attribute: Attribute
    applyBehaviours: (Card -> Card) list
}

module MonsterDraft =
    let monster name level atk def monsterType attribute =
        {
            name = name
            level = level
            atk = atk
            def = def
            monsterType = monsterType
            attribute = attribute
            applyBehaviours = []
        }

    let buff (eligible: Eligible) (statBuff: Buff) (draft: MonsterDraft) =
        { draft with
            applyBehaviours = draft.applyBehaviours @ [ MonsterDraftBuffImpl.monsterBuffLayer eligible statBuff ] }

    let onFlip resolveFlip (draft: MonsterDraft) =
        { draft with
            applyBehaviours = draft.applyBehaviours @ [ MonsterDraftFlipImpl.onFlipLayer resolveFlip ] }

    let onFlipLookReorder lookCount (draft: MonsterDraft) = onFlip (LookReorder.resolve lookCount) draft

    let onChangeToAttack resolveChangeToAttack (draft: MonsterDraft) =
        { draft with
            applyBehaviours =
                draft.applyBehaviours @ [ MonsterDraftPositionChangeImpl.onChangeToAttackLayer resolveChangeToAttack ] }

    let onChangeToDefense resolveChangeToDefense (draft: MonsterDraft) =
        { draft with
            applyBehaviours =
                draft.applyBehaviours @ [ MonsterDraftPositionChangeImpl.onChangeToDefenseLayer resolveChangeToDefense ] }

    let build draft =
        DraftBuildImpl.buildMonster draft.name draft.level draft.atk draft.def draft.monsterType draft.attribute draft.applyBehaviours
