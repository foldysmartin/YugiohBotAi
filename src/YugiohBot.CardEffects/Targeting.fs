namespace YugiohBot.CardEffects

open YugiohBot.Duel

module Targeting =
    let selectOpponentMonster resolveTarget state =
        TargetSelectionEffects.selectOpponentMonster resolveTarget state

    let returnOpponentToHand state = TargetSelectionEffects.returnOpponentMonsterToHand state

    let destroyOpponentMonster state = TargetSelectionEffects.destroyOpponentMonster state
