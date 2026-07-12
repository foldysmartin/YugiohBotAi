namespace YugiohBot.CardEffects

open YugiohBot.Duel

[<NoEquality; NoComparison>]
type SpellDraft = {
    name: string
    spellType: SpellType
    applyBehaviours: (Card -> Card) list
}

module SpellDraft =
    let field name =
        {
            name = name
            spellType = Field
            applyBehaviours = []
        }

    let equip name =
        {
            name = name
            spellType = Equip
            applyBehaviours = []
        }

    let normal name =
        {
            name = name
            spellType = Normal
            applyBehaviours = []
        }

    let buff eligible buff draft =
        let layer =
            match draft.spellType with
            | Field -> SpellDraftBuffImpl.fieldBuffLayer eligible buff
            | Equip -> SpellDraftBuffImpl.equipBuffLayer eligible buff
            | Normal -> failwith "SpellDraft.buff applies only to field and equip spells"

        { draft with applyBehaviours = draft.applyBehaviours @ [ layer ] }

    let private requireNormal spellType stepName =
        if spellType <> Normal then
            failwith $"{stepName} applies only to normal spells"

    let lifeGainActivePlayer amount draft =
        requireNormal draft.spellType "SpellDraft.lifeGainActivePlayer"

        { draft with
            applyBehaviours =
                draft.applyBehaviours @ [ SpellDraftNormalImpl.lifeGainActivePlayerLayer amount ] }

    let lifeGainSelectedPlayer amount draft =
        requireNormal draft.spellType "SpellDraft.lifeGainSelectedPlayer"

        { draft with
            applyBehaviours =
                draft.applyBehaviours @ [ SpellDraftNormalImpl.lifeGainSelectedPlayerLayer amount ] }

    let swapAttackDefense draft =
        requireNormal draft.spellType "SpellDraft.swapAttackDefense"

        { draft with
            applyBehaviours = draft.applyBehaviours @ [ SpellDraftNormalImpl.swapAttackDefenseLayer ] }

    let build draft = DraftBuildImpl.buildSpell draft.name draft.spellType draft.applyBehaviours
