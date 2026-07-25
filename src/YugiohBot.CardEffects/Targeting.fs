namespace YugiohBot.CardEffects

open YugiohBot.Duel

module Targeting =
    let destroyOneMatching destroyFilter selectFilter state =
        TargetSelectionEffects.destroyOneMatching destroyFilter selectFilter state

    let returnOneMatching selectFilter state =
        TargetSelectionEffects.returnOneMatching selectFilter state
