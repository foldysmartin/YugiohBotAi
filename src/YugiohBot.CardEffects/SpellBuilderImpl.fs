namespace YugiohBot.CardEffects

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
            spellType = Field
            applyBehaviours = []
        }

    let equip name : Draft =
        {
            name = name
            spellType = Equip
            applyBehaviours = []
        }

    let normal name : Draft =
        {
            name = name
            spellType = Normal
            applyBehaviours = []
        }

    let buff (eligible: Eligible) (buff: Buff) (draft: Draft) : Draft =
        let layer =
            match draft.spellType with
            | Field -> SpellDraftBuffImpl.fieldBuffLayer eligible buff
            | Equip -> SpellDraftBuffImpl.equipBuffLayer eligible buff
            | Normal -> failwith "internal invariant: buff layer applies only to field and equip spells"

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

