namespace YugiohBot.Duel

/// <summary>
/// Internal chain link resolve storage and fast-action window control.
/// Resolve functions stay length-aligned with <see cref="T:YugiohBot.Duel.GameState"/>.Chain via card id keys.
/// </summary>
module internal ChainController =

    open System.Collections.Concurrent

    let private resolveByCardId = ConcurrentDictionary<CardId, GameState -> Events>()

    let mutable private consecutivePasses = 0

    let private opponentOf = function
        | Player1 -> Player2
        | Player2 -> Player1

    let private controllerOf (state: GameState) (cardId: CardId) : PlayerId option =
        match GameQueriesImpl.findCardLocation state cardId with
        | OnField (player, _) -> Some player
        | InGraveyard player -> Some player
        | InHand player -> Some player
        | InDeck player -> Some player
        | NotFound -> None

    let registerActivation (state: GameState) (cardId: CardId) (resolve: GameState -> Events) : GameState =
        resolveByCardId.[cardId] <- resolve
        { state with Chain = state.Chain @ [ cardId ] }

    let private clearResolves (cardIds: CardId list) =
        for cardId in cardIds do
            resolveByCardId.TryRemove(cardId) |> ignore

    let private dropLastLink (chain: CardId list) : CardId list =
        match List.rev chain with
        | [] -> []
        | _ :: rest -> List.rev rest

    /// <summary>Resolve chain links last-in-first-out. Aborts remaining links when GameOver is set.</summary>
    let resolveLIFO (foldEvents: GameState -> Events -> GameState) (state: GameState) : GameState =
        let rec loop (current: GameState) : GameState =
            match List.rev current.Chain with
            | [] ->
                { current with
                    PendingResolution = None
                    ActivePlayer = current.PlayerTurn }
            | cardId :: _ ->
                let resolve =
                    match resolveByCardId.TryRemove(cardId) with
                    | true, r -> r
                    | false, _ -> fun _ -> []

                let stateWithoutLink = { current with Chain = dropLastLink current.Chain }
                let events = resolve stateWithoutLink
                let afterEvents =
                    if List.isEmpty events then
                        stateWithoutLink
                    else
                        foldEvents stateWithoutLink events

                if afterEvents.GameOver.IsSome then
                    clearResolves afterEvents.Chain
                    { afterEvents with
                        Chain = []
                        PendingResolution = None
                        ActivePlayer = afterEvents.PlayerTurn }
                else
                    loop afterEvents

        consecutivePasses <- 0
        loop state

    let private activateActionsFor (state: GameState) (player: PlayerId) : GameAction list =
        let zones = state.Zones.[player]

        let fromHand =
            zones.Hand
            |> List.choose (fun card ->
                if card.canActivate state then Some (Activate card.id) else None)

        let fromSpellTrap =
            zones.SpellTrapZones
            |> List.choose id
            |> List.choose (fun spellTrap ->
                if spellTrap.Position = FaceDown && spellTrap.Card.canActivate state then
                    Some (Activate spellTrap.Card.id)
                else
                    None)

        let fromField =
            match zones.FieldZone with
            | Some fieldSpell when fieldSpell.Position = FaceDown && fieldSpell.Card.canActivate state ->
                [ Activate fieldSpell.Card.id ]
            | _ -> []

        fromHand @ fromSpellTrap @ fromField

    let private windowChoices (state: GameState) (answering: PlayerId) : GameAction list =
        Pass :: activateActionsFor state answering

    /// <summary>
    /// Open a response window after a chain link was declared.
    /// Priority goes to the opponent of the controller of the newest link.
    /// </summary>
    let openResponseWindow (state: GameState) : GameState =
        consecutivePasses <- 0

        let answering =
            match List.tryLast state.Chain with
            | Some cardId ->
                match controllerOf state cardId with
                | Some controller -> opponentOf controller
                | None -> opponentOf state.PlayerTurn
            | None -> state.PlayerTurn

        let stateForChoices = { state with ActivePlayer = answering; PendingResolution = None }
        let choices = windowChoices stateForChoices answering

        { state with
            ActivePlayer = answering
            PendingResolution = Some (FastActionWindow (choices, fun _ -> Error (ActionNotAvailable Pass))) }

    /// <summary>After declare: open a fast-action window for responses.</summary>
    let afterChainLinkDeclared (state: GameState) : GameState =
        openResponseWindow state

    let handlePass (foldEvents: GameState -> Events -> GameState) (state: GameState) : GameState =
        consecutivePasses <- consecutivePasses + 1

        if consecutivePasses >= 2 then
            resolveLIFO foldEvents state
        else
            let answering = opponentOf state.ActivePlayer
            let stateForChoices = { state with ActivePlayer = answering; PendingResolution = None }
            let choices = windowChoices stateForChoices answering

            { state with
                ActivePlayer = answering
                PendingResolution = Some (FastActionWindow (choices, fun _ -> Error (ActionNotAvailable Pass))) }

    let resetPassStreak () =
        consecutivePasses <- 0

    let isFaceUpSpellOrTrap (state: GameState) (cardId: CardId) : bool =
        match GameQueriesImpl.findCardLocation state cardId with
        | OnField (player, FieldZone.SpellTrapZone index) ->
            match state.Zones.[player].SpellTrapZones.[index] with
            | Some { Position = FaceUp; Card = card } ->
                match card.info with
                | CardInfo.Spell _
                | CardInfo.Trap _ -> true
                | CardInfo.Monster _ -> false
            | _ -> false
        | OnField (player, FieldSpellZone) ->
            match state.Zones.[player].FieldZone with
            | Some { Position = FaceUp; Card = card } ->
                match card.info with
                | CardInfo.Spell _
                | CardInfo.Trap _ -> true
                | CardInfo.Monster _ -> false
            | _ -> false
        | _ -> false
