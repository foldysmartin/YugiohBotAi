namespace YugiohBot.CardEffects

open YugiohBot.Duel

module Targeting =
    let destroyOneMatching destroyFilter selectFilter state =
        TargetSelectionEffects.destroyOneMatching destroyFilter selectFilter state

    let returnOneMatching selectFilter state =
        TargetSelectionEffects.returnOneMatching selectFilter state

    let returnAllMatching selectFilter sourceCardId state =
        TargetSelectionEffects.returnAllMatching selectFilter sourceCardId state

    let lookReorder lookCount sourceCardId state =
        LookReorder.resolve lookCount sourceCardId state

    let drawForController count sourceCardId state =
        TargetSelectionEffects.drawForController count sourceCardId state
