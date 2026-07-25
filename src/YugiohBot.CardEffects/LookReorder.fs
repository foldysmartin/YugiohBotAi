namespace YugiohBot.CardEffects

module internal LookReorder =

    open YugiohBot.Duel

    /// Set when a look-reorder resolve emits <c>LookedAtDeck</c>; gates the follow-up reorder trigger
    /// so only the source flip card opens deck-reorder input.
    let mutable private pendingReorderSource: CardId option = None

    let private controllerOf (state: GameState) (sourceCardId: CardId) : PlayerId option =
        match GameQueries.findCardLocation state sourceCardId with
        | OnField (owner, _) -> Some owner
        | InGraveyard owner -> Some owner
        | _ -> None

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

    let awaitReorderFromVisibilityFor (sourceCardId: CardId) (state: GameState) : Result<ActionResolution, GameError> =
        match pendingReorderSource with
        | Some id when id = sourceCardId ->
            pendingReorderSource <- None
            awaitReorderFromVisibility state
        | _ -> Ok (ActionResolution.Resolvable (fun _ -> []))

    let resolve (lookCount: int) (sourceCardId: CardId) (_state: GameState) : Result<ActionResolution, GameError> =
        Ok (
            ActionResolution.Resolvable (fun resolveState ->
                match controllerOf resolveState sourceCardId with
                | None -> []
                | Some player ->
                    let deck = resolveState.Zones.[player].Deck
                    let count = min lookCount (List.length deck)

                    if count = 0 then
                        []
                    else
                        pendingReorderSource <- Some sourceCardId
                        let looked, _rest = List.splitAt count deck
                        let lookedIds = looked |> List.map (fun card -> card.id)
                        [ LookedAtDeck (player, lookedIds) ])
        )
