namespace YugiohBot.CardEffects

[<AutoOpen>]
module CardEffects =
    let monsterCard = Cards.monsterCard
    let blueMedicineCard = BlueMedicine.blueMedicineCard
    let mooyanCurryCard = MooyanCurry.mooyanCurryCard
    let shieldAndSwordCard = ShieldAndSword.shieldAndSwordCard
    let lookReorderResolveFlip = FlipLookReorder.lookReorderResolveFlip

module Filters =
    let hasType = FiltersImpl.hasType
    let hasAttribute = FiltersImpl.hasAttribute
    let anyOf = FiltersImpl.anyOf
    let allOf = FiltersImpl.allOf
    let faceUp = FiltersImpl.faceUp
