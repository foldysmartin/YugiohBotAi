namespace YugiohBot.CardEffects

open YugiohBot.Board

open YugiohBot.Duel
module internal CardSelfRef =

    /// Builds a `Card` record whose hook functions can safely refer to the card itself.
    let build (builder: (unit -> Card) -> Card) : Card =
        let cardRef = ref Unchecked.defaultof<Card>
        let self () = !cardRef
        cardRef := builder self
        !cardRef
