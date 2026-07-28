namespace YugiohBot.CardEffects

open YugiohBot.Board

open YugiohBot.Duel
module Monster =
    type T = private Draft of MonsterBuilderImpl.MonsterDraft

    type TriggerWhen =
        | OnEnterEndPhase
        | TurnEnd

    let create name level atk def monsterType attribute =
        MonsterBuilderImpl.create name level atk def monsterType attribute |> Draft

    let withBuff filter buff (Draft draft) =
        MonsterBuilderImpl.withBuff filter buff draft |> Draft

    let withFlip resolveFlip (Draft draft) =
        MonsterBuilderImpl.withFlip resolveFlip draft |> Draft

    let withTrigger when_ resolveTrigger (Draft draft) =
        let implWhen =
            match when_ with
            | OnEnterEndPhase -> MonsterDraftTriggerImpl.OnEnterEndPhase
            | TurnEnd -> MonsterDraftTriggerImpl.TurnEnd

        MonsterBuilderImpl.withTrigger implWhen resolveTrigger draft |> Draft

    let withChangeToAttack resolveChangeToAttack (Draft draft) =
        MonsterBuilderImpl.withChangeToAttack resolveChangeToAttack draft |> Draft

    let withChangeToDefense resolveChangeToDefense (Draft draft) =
        MonsterBuilderImpl.withChangeToDefense resolveChangeToDefense draft |> Draft

    let withHandEquipTo filter (Draft draft) =
        MonsterBuilderImpl.withHandEquipTo filter draft |> Draft

    let withOriginalAttackDefenseWhileEquipped (Draft draft) =
        MonsterBuilderImpl.withOriginalAttackDefenseWhileEquipped draft |> Draft

    let withCannotNormalSummonOrSet (Draft draft) =
        MonsterBuilderImpl.withCannotNormalSummonOrSet draft |> Draft

    let withSpecialSummonByTributing filter (Draft draft) =
        MonsterBuilderImpl.withSpecialSummonByTributing filter draft |> Draft

    let build (Draft draft) = MonsterBuilderImpl.build draft
