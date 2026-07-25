namespace YugiohBot.CardEffects

module internal TargetSelectionEffects =

    open YugiohBot.Duel

    /// Source id for filters that ignore it (e.g. <c>opponentMonster</c>) until <c>self</c> exists.
    let private unusedSourceId: CardId = System.Guid.Empty

    let private legalTargetIds (selectFilter: FieldTargetFilter) (state: GameState) : CardId list =
        selectFilter state unusedSourceId

    let private selectOneMatching
        (selectFilter: FieldTargetFilter)
        (resolveTarget: CardId -> ActionResolution)
        (state: GameState)
        : Result<ActionResolution, GameError> =
        match legalTargetIds selectFilter state with
        | [] -> Ok (ActionResolution.Resolvable (fun _ -> []))
        | targetIds ->
            let choices =
                targetIds |> List.map (fun targetId -> SelectTarget (Target.Card targetId))

            Ok (
                ActionResolution.AwaitingInput (
                    choices,
                    fun action ->
                        match action with
                        | SelectTarget (Target.Card targetId) when List.contains targetId targetIds ->
                            Ok (resolveTarget targetId)
                        | SelectTarget target -> Error (InvalidSelectTarget target)
                        | action -> Error (ActionNotAvailable action)
                )
            )

    let private stillLegalSelect
        (selectFilter: FieldTargetFilter)
        (resolveState: GameState)
        (targetId: CardId)
        : bool =
        legalTargetIds selectFilter resolveState |> List.contains targetId

    let destroyOneMatching
        (destroyFilter: FieldTargetFilter option)
        (selectFilter: FieldTargetFilter)
        (state: GameState)
        : Result<ActionResolution, GameError> =
        selectOneMatching
            selectFilter
            (fun targetId ->
                ActionResolution.Resolvable (fun resolveState ->
                    match destroyFilter with
                    | None ->
                        if stillLegalSelect selectFilter resolveState targetId then
                            [ Destroyed targetId ]
                        else
                            []
                    | Some destroyFilter ->
                        // Reveal matrix for Some destroyFilter is added with Reaper; until then:
                        // still-legal select + passes destroyFilter → Destroyed, else [].
                        if
                            stillLegalSelect selectFilter resolveState targetId
                            && (destroyFilter resolveState unusedSourceId |> List.contains targetId)
                        then
                            [ Destroyed targetId ]
                        else
                            []))
            state

    let returnOneMatching
        (selectFilter: FieldTargetFilter)
        (state: GameState)
        : Result<ActionResolution, GameError> =
        selectOneMatching
            selectFilter
            (fun targetId ->
                ActionResolution.Resolvable (fun resolveState ->
                    if stillLegalSelect selectFilter resolveState targetId then
                        [ ReturnedToHand targetId ]
                    else
                        []))
            state
