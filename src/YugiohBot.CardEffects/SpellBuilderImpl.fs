namespace YugiohBot.CardEffects

open YugiohBot.Board

open YugiohBot.Duel
module internal SpellBuilderImpl =

    [<NoEquality; NoComparison>]
    type Draft = {
        name: string
        spellType: SpellType
        applyBehaviours: (Card -> Card) list
    }

    let field name : Draft =
        {
            name = name
            spellType = SpellType.Field
            applyBehaviours = []
        }

    let equip name : Draft =
        {
            name = name
            spellType = SpellType.Equip
            applyBehaviours = []
        }

    let normal name : Draft =
        {
            name = name
            spellType = SpellType.Normal
            applyBehaviours = []
        }

    let buff (filter: Filter) (buff: Buff) (draft: Draft) : Draft =
        let layer =
            match draft.spellType with
            | SpellType.Field -> SpellDraftBuffImpl.fieldBuffLayer filter buff
            | SpellType.Equip -> SpellDraftBuffImpl.equipBuffLayer filter buff
            | SpellType.Normal -> failwith "internal invariant: buff layer applies only to field and equip spells"

        { draft with applyBehaviours = draft.applyBehaviours @ [ layer ] }

    let lifeGainActivePlayer (amount: int) (draft: Draft) : Draft =
        { draft with
            applyBehaviours =
                draft.applyBehaviours @ [ SpellDraftNormalImpl.lifeGainActivePlayerLayer amount ] }

    let lifeGainSelectedPlayer (amount: int) (draft: Draft) : Draft =
        { draft with
            applyBehaviours =
                draft.applyBehaviours @ [ SpellDraftNormalImpl.lifeGainSelectedPlayerLayer amount ] }

    let swapAttackDefense (draft: Draft) : Draft =
        { draft with
            applyBehaviours = draft.applyBehaviours @ [ SpellDraftNormalImpl.swapAttackDefenseLayer ] }

    let build (draft: Draft) : Card =
        DraftBuildImpl.buildSpell draft.name draft.spellType draft.applyBehaviours

