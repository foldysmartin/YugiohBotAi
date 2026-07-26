namespace YugiohBot.CardEffects

open YugiohBot.Board

open YugiohBot.Duel
module internal MonsterBuilderImpl =

    type MonsterDraft = {
        name: string
        level: int
        atk: int
        def: int
        monsterType: MonsterType
        attribute: Attribute
        effectBehaviours: (Card -> Card) list
        buffBehaviours: (Card -> Card) list
    }

    let create name level atk def monsterType attribute =
        {
            name = name
            level = level
            atk = atk
            def = def
            monsterType = monsterType
            attribute = attribute
            effectBehaviours = []
            buffBehaviours = []
        }

    let withBuff (filter: Filter) (statBuff: Buff) (draft: MonsterDraft) =
        { draft with
            buffBehaviours = draft.buffBehaviours @ [ MonsterDraftBuffImpl.monsterBuffLayer filter statBuff ] }

    let withFlip resolveFlip (draft: MonsterDraft) =
        { draft with
            effectBehaviours = draft.effectBehaviours @ [ MonsterDraftFlipImpl.onFlipLayer resolveFlip ] }

    let withTrigger when_ resolveTrigger (draft: MonsterDraft) =
        { draft with
            effectBehaviours =
                draft.effectBehaviours
                @ [ MonsterDraftTriggerImpl.onTriggerLayer when_ resolveTrigger ] }

    let withChangeToAttack resolveChangeToAttack (draft: MonsterDraft) =
        { draft with
            effectBehaviours =
                draft.effectBehaviours @ [ MonsterDraftPositionChangeImpl.onChangeToAttackLayer resolveChangeToAttack ] }

    let withChangeToDefense resolveChangeToDefense (draft: MonsterDraft) =
        { draft with
            effectBehaviours =
                draft.effectBehaviours @ [ MonsterDraftPositionChangeImpl.onChangeToDefenseLayer resolveChangeToDefense ] }

    let withHandEquipTo (filter: Filter) (draft: MonsterDraft) =
        { draft with
            effectBehaviours = draft.effectBehaviours @ [ MonsterDraftHandEquipImpl.handEquipLayer filter ] }

    let withOriginalAttackDefenseWhileEquipped (draft: MonsterDraft) =
        { draft with
            buffBehaviours =
                draft.buffBehaviours @ [ MonsterDraftHandEquipImpl.originalAttackDefenseWhileEquippedLayer ] }

    let withCannotNormalSummonOrSet (draft: MonsterDraft) =
        { draft with
            effectBehaviours = draft.effectBehaviours @ [ MonsterDraftSummonImpl.cannotNormalSummonOrSetLayer ] }

    let withSpecialSummonByTributing (filter: Filter) (draft: MonsterDraft) =
        { draft with
            effectBehaviours =
                draft.effectBehaviours @ [ MonsterDraftSummonImpl.specialSummonByTributingLayer filter ] }

    let build draft =
        let applyBehaviours = draft.effectBehaviours @ draft.buffBehaviours

        DraftBuildImpl.buildMonster draft.name draft.level draft.atk draft.def draft.monsterType draft.attribute applyBehaviours
