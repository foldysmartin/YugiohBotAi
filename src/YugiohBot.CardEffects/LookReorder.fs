namespace YugiohBot.CardEffects

module internal LookReorder =

    open YugiohBot.Duel

    let rec private buildPlaceDeckContinueWith (remainingLooked: Card list) : GameAction -> Result<ActionResolution, GameError> =
        fun action ->
            match action with
            | SelectTarget (Target.Card cardId) ->
                if not (remainingLooked |> List.exists (fun card -> card.id = cardId)) then
                    Error (InvalidSelectTarget (Target.Card cardId))
                else
                    let remainingAfter =
                        remainingLooked |> List.filter (fun card -> card.id <> cardId)

                    if List.isEmpty remainingAfter then
                        Ok (ActionResolution.Resolved [ PlacedOnDeckTop cardId ])
                    else
                        let choices =
                            remainingAfter |> List.map (fun card -> SelectTarget (Target.Card card.id))

                        Ok (
                            ActionResolution.AwaitingInput (
                                [ PlacedOnDeckTop cardId ],
                                choices,
                                buildPlaceDeckContinueWith remainingAfter
                            )
                        )
            | other -> Error (ActionNotAvailable other)

    let resolve (lookCount: int) (state: GameState) : Result<ActionResolution, GameError> =
        let player = state.ActivePlayer
        let deck = state.Zones.[player].Deck
        let count = min lookCount (List.length deck)

        if count = 0 then
            Ok (ActionResolution.Resolved [])
        else
            let looked, _rest = List.splitAt count deck
            let lookedIds = looked |> List.map (fun card -> card.id)

            Ok (
                ActionResolution.AwaitingInput (
                    [ LookedAtDeck (player, lookedIds) ],
                    looked |> List.map (fun card -> SelectTarget (Target.Card card.id)),
                    buildPlaceDeckContinueWith looked
                )
            )
