namespace YugiohBot.CardEffects

open YugiohBot.Duel

module CardEffects =
    let monsterCard name attack defense level monsterType attribute =
        Cards.monsterCard name attack defense level monsterType attribute

    let blueMedicineCard () = BlueMedicine.blueMedicineCard ()
    let mooyanCurryCard () = MooyanCurry.mooyanCurryCard ()
    let shieldAndSwordCard () = ShieldAndSword.shieldAndSwordCard ()
    let lookReorderResolveFlip lookCount state = FlipLookReorder.lookReorderResolveFlip lookCount state
