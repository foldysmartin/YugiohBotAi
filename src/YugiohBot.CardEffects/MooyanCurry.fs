namespace YugiohBot.CardEffects

module internal MooyanCurry =

    open YugiohBot.Duel

    let private continueWith (card: Card) (action: GameAction) : Result<ActionResolution, GameError> =
        match action with
        | SelectPlayer player ->
            Ok (
                ActionResolution.Resolved [
                    Activated card.id
                    LifePointsGained (player, 200)
                    SentToGraveyard card.id
                ]
            )
        | other -> Error (ActionNotAvailable other)

    let private activate (_state: GameState) (card: Card) : Result<ActionResolution, GameError> =
        Ok (
            ActionResolution.AwaitingInput (
                [],
                [ SelectPlayer Player1; SelectPlayer Player2 ],
                continueWith card
            )
        )

    let mooyanCurryCard () : Card =
        SpellCards.normalSpellCard "Mooyan Curry" activate SpellCards.defaultDestroy SpellCards.noContinuousEffect
