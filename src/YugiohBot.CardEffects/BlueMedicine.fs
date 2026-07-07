namespace YugiohBot.CardEffects

module internal BlueMedicine =

    open YugiohBot.Duel

    let private activate (state: GameState) (card: Card) : Result<ActionResolution, GameError> =
        Ok (
            ActionResolution.Resolved [
                Activated card.id
                LifePointsGained (state.ActivePlayer, 400)
                SentToGraveyard card.id
            ]
        )

    let blueMedicineCard () : Card =
        SpellCards.normalSpellCard "Blue Medicine" activate SpellCards.defaultDestroy SpellCards.noContinuousEffect
