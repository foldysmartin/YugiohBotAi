namespace YugiohBot.CardEffects

module internal MonsterDraftTriggerImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    type TriggerWhen =
        | OnEnterEndPhase
        | TurnEnd

    let private resolutionFromResult (result: Result<ActionResolution, DuelError>) : ActionResolution option =
        match result with
        | Ok resolution -> Some resolution
        // (* ! *) Catalog trigger resolvers return Ok for legal board states; Error is a no-op fallthrough.
        | Error _ -> Some (ActionResolution.Resolvable (fun _ -> []))

    let onTriggerLayer
        (when_: TriggerWhen)
        (resolveTrigger: CardId -> Board.BoardState -> Result<ActionResolution, DuelError>)
        (card: Card)
        : Card =
        TriggerComposition.wrapTrigger (fun state event ->
            match when_, event with
            | OnEnterEndPhase, Event.EnterEndPhase ->
                match BoardQueries.findCardLocation state card.Data.id with
                | Some (BoardQueries.OnField _) ->
                    resolutionFromResult (resolveTrigger card.Data.id state)
                | _ -> None
            | TurnEnd, TurnEnded ->
                match BoardQueries.findCardLocation state card.Data.id with
                | Some (BoardQueries.OnField _) ->
                    resolutionFromResult (resolveTrigger card.Data.id state)
                | _ -> None
            | _ -> None) card
