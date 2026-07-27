namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>
/// Pure chain and fast-action window control. Window scratch lives on
/// <see cref="F:YugiohBot.Duel.PendingResolution.FastActionWindow"/>.
/// </summary>
module internal ChainController =

    let private opponentOf = DuelStateAccess.opponent

    let private boardOf (state: GameState) =
        DuelStateAccess.boardOfGameState state

    let private controllerOf (state: GameState) (cardId: CardId) : PlayerId option =
        match BoardQueries.findCardLocation (boardOf state) cardId with
        | Some (BoardQueries.OnField (player, _)) -> Some player
        | Some (BoardQueries.InGraveyard player) -> Some player
        | Some (BoardQueries.InHand player) -> Some player
        | Some (BoardQueries.InDeck player) -> Some player
        | None -> None

    let registerActivation (state: GameState) (cardId: CardId) (resolve: Board.BoardState -> Events) : GameState =
        { state with Chain = Chain.FromLinks (state.Chain.Links @ [ cardId, resolve ]) }

    let private dropLastLink (chain: Chain) : Chain =
        match List.rev chain.Links with
        | [] -> Chain.Empty
        | _ :: rest -> Chain.FromLinks (List.rev rest)

    let private currentOnClose (state: GameState) : (GameState -> GameState) option =
        match state.PendingResolution with
        | Some (FastActionWindow (_, _, onClose)) -> onClose
        | _ -> None

    let private clearWindowShell (state: GameState) : GameState =
        { state with
            PendingResolution = None
            AnsweringPlayer = state.PlayerTurn }

    let private finishWindow (state: GameState) : GameState =
        let onClose = currentOnClose state
        let cleared = clearWindowShell state

        match onClose with
        | Some apply -> apply cleared
        | None -> cleared

    let private discardWindowContinuation (state: GameState) : GameState =
        clearWindowShell state

    /// <summary>Resolve chain links last-in-first-out. Aborts remaining links when GameOver is set.</summary>
    let resolveLIFO (foldEvents: GameState -> Events -> GameState) (state: GameState) : GameState =
        let rec loop (current: GameState) : GameState =
            match List.rev current.Chain.Links with
            | [] ->
                match current.PendingResolution with
                | Some (CardInput _) -> current
                | Some (FastActionWindow _)
                | None -> finishWindow current
            | (cardId, resolve) :: _ ->
                let stateWithoutLink = { current with Chain = dropLastLink current.Chain }

                let stateForResolve =
                    match controllerOf stateWithoutLink cardId with
                    | Some owner -> { stateWithoutLink with AnsweringPlayer = owner }
                    | None -> stateWithoutLink

                let events = resolve (boardOf stateForResolve)
                let afterEvents =
                    if List.isEmpty events then
                        stateForResolve
                    else
                        foldEvents stateForResolve events

                if afterEvents.GameOver.IsSome then
                    let cleared = discardWindowContinuation afterEvents

                    { cleared with
                        Chain = Chain.Empty
                        PendingResolution = None
                        AnsweringPlayer = cleared.PlayerTurn }
                else
                    match afterEvents.PendingResolution with
                    | Some (CardInput _) -> afterEvents
                    | Some (FastActionWindow _)
                    | None -> loop afterEvents

        loop state

    let private isTrap (data: CardData) =
        match data.info with
        | CardInfo.Trap _ -> true
        | _ -> false

    let private tryTrapActivate (state: GameState) (data: CardData) : GameAction option =
        if not (isTrap data) then
            None
        else
            match Map.tryFind data.id state.Effects with
            | Some effects when effects.canActivate (boardOf state) -> Some (Activate data.id)
            | _ -> None

    /// <summary>
    /// Fast-window activates only. Spells/equips activate from main-phase aggregation; traps only here.
    /// </summary>
    let private activateActionsFor (state: GameState) (player: PlayerId) : GameAction list =
        let zones = state.Zones.[player]

        let fromHand =
            zones.Hand |> List.choose (tryTrapActivate state)

        let fromSpellTrap =
            zones.SpellTrapZones
            |> List.choose id
            |> List.choose (fun spellTrap ->
                if spellTrap.Position = FaceDown then
                    tryTrapActivate state spellTrap.Card
                else
                    None)

        let fromField =
            match zones.FieldZone with
            | Some fieldSpell when fieldSpell.Position = FaceDown ->
                tryTrapActivate state fieldSpell.Card |> Option.toList
            | _ -> []

        fromHand @ fromSpellTrap @ fromField

    let private windowChoices (state: GameState) (answering: PlayerId) : GameAction list =
        Pass :: activateActionsFor state answering

    let private withFastActionWindow
        (state: GameState)
        (answering: PlayerId)
        (passStreak: int)
        (onClose: (GameState -> GameState) option)
        : GameState =
        let stateForChoices =
            { state with
                AnsweringPlayer = answering
                PendingResolution = Some (FastActionWindow ([], passStreak, onClose)) }

        let choices = windowChoices stateForChoices answering

        { state with
            AnsweringPlayer = answering
            PendingResolution = Some (FastActionWindow (choices, passStreak, onClose)) }

    let openResponseWindow (state: GameState) : GameState =
        let onClose = currentOnClose state

        let answering =
            match List.tryLast state.Chain.Links with
            | Some (cardId, _) ->
                match controllerOf state cardId with
                | Some controller -> opponentOf controller
                | None -> opponentOf state.PlayerTurn
            | None -> state.PlayerTurn

        withFastActionWindow state answering 0 onClose

    let afterChainLinkDeclared (state: GameState) : GameState =
        openResponseWindow state

    let openOpportunityWindow (state: GameState) (onClose: (GameState -> GameState) option) : GameState =
        withFastActionWindow state state.PlayerTurn 0 onClose

    let handlePass (foldEvents: GameState -> Events -> GameState) (state: GameState) : GameState =
        match state.PendingResolution with
        | Some (FastActionWindow (_, passStreak, onClose)) ->
            let streak = passStreak + 1

            if streak >= 2 then
                let state = { state with PendingResolution = Some (FastActionWindow ([], streak, onClose)) }

                if not state.Chain.IsEmpty then
                    resolveLIFO foldEvents state
                else
                    finishWindow state
            else
                let answering = opponentOf state.AnsweringPlayer
                withFastActionWindow state answering streak onClose
        | _ -> state

    let resetPassStreak (state: GameState) : GameState =
        match state.PendingResolution with
        | Some (FastActionWindow (choices, _, onClose)) ->
            { state with PendingResolution = Some (FastActionWindow (choices, 0, onClose)) }
        | _ -> state

    let isFaceUpSpellOrTrap (state: GameState) (cardId: CardId) : bool =
        match BoardQueries.findCardLocation (boardOf state) cardId with
        | Some (BoardQueries.OnField (player, FieldZone.SpellTrapZone index)) ->
            match state.Zones.[player].SpellTrapZones.[index] with
            | Some { Position = FaceUp; Card = card } ->
                match card.info with
                | CardInfo.Spell _
                | CardInfo.Trap _ -> true
                | CardInfo.Monster _ -> false
            | _ -> false
        | Some (BoardQueries.OnField (player, FieldSpellZone)) ->
            match state.Zones.[player].FieldZone with
            | Some { Position = FaceUp; Card = card } ->
                match card.info with
                | CardInfo.Spell _
                | CardInfo.Trap _ -> true
                | CardInfo.Monster _ -> false
            | _ -> false
        | _ -> false
