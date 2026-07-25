namespace YugiohBot.CardEffects

module internal LookReorder =

    open YugiohBot.Duel

    let rec private buildPlaceDeckContinueWith
        (remainingLooked: Card list)
        (placedSoFar: CardId list)
        : GameAction -> Result<ActionResolution, GameError> =
        fun action ->
            match action with
            | SelectTarget (Target.Card cardId) ->
                if not (remainingLooked |> List.exists (fun card -> card.id = cardId)) then
                    Error (InvalidSelectTarget (Target.Card cardId))
                else
                    let remainingAfter =
                        remainingLooked |> List.filter (fun card -> card.id <> cardId)

                    let placedAfter = placedSoFar @ [ cardId ]

                    if List.isEmpty remainingAfter then
                        Ok (
                            ActionResolution.Resolvable (fun _ ->
                                placedAfter |> List.map PlacedOnDeckTop)
                        )
                    else
                        let choices =
                            remainingAfter |> List.map (fun card -> SelectTarget (Target.Card card.id))

                        Ok (
                            ActionResolution.AwaitingInput (
                                choices,
                                buildPlaceDeckContinueWith remainingAfter placedAfter
                            )
                        )
            | other -> Error (ActionNotAvailable other)

    let awaitReorderFromVisibility (state: GameState) : Result<ActionResolution, GameError> =
        let looked =
            state.AdditionalVisibility
            |> List.choose (fun entry ->
                match entry.scope with
                | Private player when player = state.ActivePlayer -> Some entry.card
                | Public
                | Private _ -> None)

        if List.isEmpty looked then
            Ok (ActionResolution.Resolvable (fun _ -> []))
        else
            Ok (
                ActionResolution.AwaitingInput (
                    looked |> List.map (fun card -> SelectTarget (Target.Card card.id)),
                    buildPlaceDeckContinueWith looked []
                )
            )

    let resolve (lookCount: int) (_state: GameState) : Result<ActionResolution, GameError> =
        Ok (
            ActionResolution.Resolvable (fun resolveState ->
                let player = resolveState.ActivePlayer
                let deck = resolveState.Zones.[player].Deck
                let count = min lookCount (List.length deck)

                if count = 0 then
                    []
                else
                    let looked, _rest = List.splitAt count deck
                    let lookedIds = looked |> List.map (fun card -> card.id)
                    [ LookedAtDeck (player, lookedIds) ])
        )
