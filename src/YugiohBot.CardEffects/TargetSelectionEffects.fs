namespace YugiohBot.CardEffects

module internal TargetSelectionEffects =

    open YugiohBot.Board

    open YugiohBot.Duel
    let private legalTargetIds
        (selectFilter: FieldTargetFilter)
        (sourceCardId: CardId)
        (state: Board.BoardState)
        : CardId list =
        selectFilter state sourceCardId

    let returnAllMatching
        (selectFilter: FieldTargetFilter)
        (sourceCardId: CardId)
        (_state: Board.BoardState)
        : Result<ActionResolution, DuelError> =
        Ok (
            ActionResolution.Resolvable (fun resolveState ->
                selectFilter resolveState sourceCardId
                |> List.map ReturnedToHand)
        )

    let private selectOneMatching
        (selectFilter: FieldTargetFilter)
        (sourceCardId: CardId)
        (resolveTarget: CardId -> ActionResolution)
        (state: Board.BoardState)
        : Result<ActionResolution, DuelError> =
        match legalTargetIds selectFilter sourceCardId state with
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
        (sourceCardId: CardId)
        (resolveState: Board.BoardState)
        (targetId: CardId)
        : bool =
        legalTargetIds selectFilter sourceCardId resolveState |> List.contains targetId

    let private isFaceDownOnField (state: Board.BoardState) (cardId: CardId) : bool option =
        state.Zones
        |> PlayerPair.toList
        |> List.tryPick (fun (_, zones) ->
            zones.MonsterZones
            |> ZoneRow.tryPick (fun monster ->
                if monster.Card.id = cardId then
                    match monster.Position with
                    | FaceDownDefense -> Some true
                    | FaceUpAttack
                    | FaceUpDefense -> Some false
                else
                    None)
            |> Option.orElse (
                zones.SpellTrapZones
                |> ZoneRow.tryPick (fun spellTrap ->
                    if spellTrap.Card.id = cardId then
                        match spellTrap.Position with
                        | FaceDown -> Some true
                        | FaceUp -> Some false
                    else
                        None)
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
        (sourceCardId: CardId)
        (resolveState: Board.BoardState)
        (targetId: CardId)
        : bool =
        destroyFilter resolveState sourceCardId |> List.contains targetId

    let destroyOneMatching
        (destroyFilter: FieldTargetFilter option)
        (selectFilter: FieldTargetFilter)
        (sourceCardId: CardId)
        (state: Board.BoardState)
        : Result<ActionResolution, DuelError> =
        selectOneMatching
            selectFilter
            sourceCardId
            (fun targetId ->
                ActionResolution.Resolvable (fun resolveState ->
                    match destroyFilter with
                    | None ->
                        if stillLegalSelect selectFilter sourceCardId resolveState targetId then
                            [ Destroyed targetId ]
                        else
                            []
                    | Some destroyFilter ->
                        if not (stillLegalSelect selectFilter sourceCardId resolveState targetId) then
                            []
                        else
                            match isFaceDownOnField resolveState targetId with
                            | None -> []
                            | Some isFaceDown ->
                                let passes =
                                    passesDestroyFilter destroyFilter sourceCardId resolveState targetId

                                match isFaceDown, passes with
                                | true, true -> [ Revealed targetId; Destroyed targetId ]
                                | true, false -> [ Revealed targetId; Unrevealed targetId ]
                                | false, true -> [ Destroyed targetId ]
                                | false, false -> []))
            state

    let returnOneMatching
        (selectFilter: FieldTargetFilter)
        (sourceCardId: CardId)
        (state: Board.BoardState)
        : Result<ActionResolution, DuelError> =
        selectOneMatching
            selectFilter
            sourceCardId
            (fun targetId ->
                ActionResolution.Resolvable (fun resolveState ->
                    if stillLegalSelect selectFilter sourceCardId resolveState targetId then
                        [ ReturnedToHand targetId ]
                    else
                        []))
            state

    let drawForController
        (count: int)
        (sourceCardId: CardId)
        (_state: Board.BoardState)
        : Result<ActionResolution, DuelError> =
        Ok (
            ActionResolution.Resolvable (fun resolveState ->
                match BoardQueries.findCardLocation resolveState sourceCardId with
                | Some (BoardQueries.OnField (controller, _))
                | Some (BoardQueries.InGraveyard controller) -> [ Drawn (controller, count) ]
                | _ -> [])
        )
