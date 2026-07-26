namespace YugiohBot.CardEffects

open YugiohBot.Board

open YugiohBot.Duel
module Targeting =
    let destroyOneMatching destroyFilter selectFilter sourceCardId state =
        TargetSelectionEffects.destroyOneMatching destroyFilter selectFilter sourceCardId state

    let returnOneMatching selectFilter sourceCardId state =
        TargetSelectionEffects.returnOneMatching selectFilter sourceCardId state

    let returnAllMatching selectFilter sourceCardId state =
        TargetSelectionEffects.returnAllMatching selectFilter sourceCardId state

    let lookReorder lookCount sourceCardId state =
        LookReorder.resolve lookCount sourceCardId state

    let drawForController count sourceCardId state =
        TargetSelectionEffects.drawForController count sourceCardId state
