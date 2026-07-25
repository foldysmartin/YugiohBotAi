namespace YugiohBot.CardEffects

module internal TargetSelectionEffects =

    open YugiohBot.Duel

    /// Source id for filters that ignore it (e.g. <c>opponentMonster</c>).
    let private unusedSourceId: CardId = System.Guid.Empty

    let private legalTargetIds (selectFilter: FieldTargetFilter) (state: GameState) : CardId list =
        selectFilter state unusedSourceId

    let returnAllMatching
        (selectFilter: FieldTargetFilter)
        (sourceCardId: CardId)
        (_state: GameState)
        : Result<ActionResolution, GameError> =
        Ok (
            ActionResolution.Resolvable (fun resolveState ->
                selectFilter resolveState sourceCardId
                |> List.map ReturnedToHand)
        )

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

    let private isFaceDownOnField (state: GameState) (cardId: CardId) : bool option =
        state.Zones
        |> Map.toList
        |> List.tryPick (fun (_, zones) ->
            zones.MonsterZones
            |> List.tryPick (function
                | Some monster when monster.Card.id = cardId ->
                    match monster.Position with
                    | FaceDownDefense -> Some true
                    | FaceUpAttack
                    | FaceUpDefense -> Some false
                | _ -> None)
            |> Option.orElse (
                zones.SpellTrapZones
                |> List.tryPick (function
                    | Some spellTrap when spellTrap.Card.id = cardId ->
                        match spellTrap.Position with
                        | FaceDown -> Some true
                        | FaceUp -> Some false
                    | _ -> None)
            )
            |> Option.orElse (
                match zones.FieldZone with
                | Some fieldSpell when fieldSpell.Card.id = cardId ->
                    match fieldSpell.Position with
                    | FaceDown -> Some true
                    | FaceUp -> Some false
                | _ -> None
            ))

    let private passesDestroyFilter
        (destroyFilter: FieldTargetFilter)
        (resolveState: GameState)
        (targetId: CardId)
        : bool =
        destroyFilter resolveState unusedSourceId |> List.contains targetId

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
                        if not (stillLegalSelect selectFilter resolveState targetId) then
                            []
                        else
                            match isFaceDownOnField resolveState targetId with
                            | None -> []
                            | Some isFaceDown ->
                                let passes = passesDestroyFilter destroyFilter resolveState targetId

                                match isFaceDown, passes with
                                | true, true -> [ Revealed targetId; Destroyed targetId ]
                                | true, false -> [ Revealed targetId; Unrevealed targetId ]
                                | false, true -> [ Destroyed targetId ]
                                | false, false -> []))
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

    let drawForController
        (count: int)
        (sourceCardId: CardId)
        (_state: GameState)
        : Result<ActionResolution, GameError> =
        Ok (
            ActionResolution.Resolvable (fun resolveState ->
                match GameQueries.findCardLocation resolveState sourceCardId with
                | OnField (controller, _) -> [ Drawn (controller, count) ]
                | _ -> [])
        )
