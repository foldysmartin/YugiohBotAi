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
        let links =
            match List.tryFindIndex (fun (id, _) -> id = cardId) state.Chain.Links with
            | Some index ->
                state.Chain.Links
                |> List.mapi (fun i (id, existing) ->
                    if i = index then
                        cardId, resolve
                    else
                        id, existing)
            | None -> state.Chain.Links @ [ cardId, resolve ]

        { state with Chain = Chain.FromLinks links }

    let private dropLastLink (chain: Chain) : Chain =
        match List.rev chain.Links with
        | [] -> Chain.Empty
        | _ :: rest -> Chain.FromLinks (List.rev rest)

    let private idle (state: GameState) : GameState =
        { state with
            PendingResolution = None
            AnsweringPlayer = state.PlayerTurn }

    let private discardWindowContinuation (state: GameState) : GameState =
        idle state

    let private isMainPhase (state: GameState) =
        match state.Phase with
        | MainPhase1
        | MainPhase2 -> true
        | _ -> false

    let private isTrap (data: CardData) =
        match data.info with
        | CardInfo.Trap _ -> true
        | _ -> false

    let private tryTrapActivate (state: GameState) (data: CardData) : Action option =
        if not (isTrap data) then
            None
        else
            match Map.tryFind data.id state.Effects with
            | Some effects when effects.canActivate (boardOf state) -> Some (Activate data.id)
            | _ -> None

    /// <summary>
    /// Fast-window activates only. Spells/equips activate from main-phase aggregation; traps only here.
    /// </summary>
    let private activateActionsFor (state: GameState) (player: PlayerId) : Action list =
        let zones = (PlayerPair.get player state.Zones)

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

    let private answeringForKind (state: GameState) (kind: WindowKind) : PlayerId =
        match kind with
        | TurnPlayerFast -> state.PlayerTurn
        | OpponentFast -> opponentOf state.PlayerTurn

    let private windowChoices (state: GameState) (answering: PlayerId) : Action list =
        Pass :: activateActionsFor state answering

    let private kindForPlayer (state: GameState) (player: PlayerId) : WindowKind =
        if player = state.PlayerTurn then
            TurnPlayerFast
        else
            OpponentFast

    /// <summary>
    /// Open a fast window for <paramref name="kind"/>. If that player has no Activates, immediately take Pass
    /// (<paramref name="onPassClose"/>).
    /// </summary>
    let rec private openWindow
        (state: GameState)
        (kind: WindowKind)
        (afterChain: GameState -> Result<GameState, DuelError>)
        (onPassClose: GameState -> Result<GameState, DuelError>)
        : Result<GameState, DuelError> =
        let answering = answeringForKind state kind
        let activates = activateActionsFor state answering

        if List.isEmpty activates then
            onPassClose (idle state)
        else
            let stateForChoices =
                { state with
                    AnsweringPlayer = answering
                    PendingResolution = Some (FastActionWindow (kind, [], afterChain, onPassClose)) }

            let choices = windowChoices stateForChoices answering

            Ok
                { state with
                    AnsweringPlayer = answering
                    PendingResolution = Some (FastActionWindow (kind, choices, afterChain, onPassClose)) }

    /// <summary>Resolve chain links last-in-first-out. Aborts remaining links when GameOver is set.</summary>
    let resolveLIFO
        (foldEvents: GameState -> Events -> Result<GameState, DuelError>)
        (afterChain: GameState -> Result<GameState, DuelError>)
        (state: GameState)
        : Result<GameState, DuelError> =
        let rec loop (current: GameState) : Result<GameState, DuelError> =
            match List.rev current.Chain.Links with
            | [] -> afterChain (idle current)
            | (cardId, resolve) :: _ ->
                // Drop the duel closure before resolving so CardInput pauses capture a chain
                // without this link (otherwise completing input would resurrect it and re-resolve).
                let stateWithoutLink = { current with Chain = dropLastLink current.Chain }

                let stateForResolve =
                    match controllerOf stateWithoutLink cardId with
                    | Some owner -> { stateWithoutLink with AnsweringPlayer = owner }
                    | None -> stateWithoutLink

                let resolveEvents = resolve (boardOf stateForResolve)

                match foldEvents stateForResolve resolveEvents with
                | Error e -> Error e
                | Ok afterEvents ->
                    // Re-attach a placeholder link so Resolved changes Board.Chain (and history),
                    // while pause closures already captured the dropped-chain state above.
                    let stateForResolved =
                        { afterEvents with
                            Chain = Chain.FromLinks (afterEvents.Chain.Links @ [ cardId, fun _ -> [] ]) }

                    match foldEvents stateForResolved [ Resolved cardId ] with
                    | Error e -> Error e
                    | Ok afterResolved ->
                        if afterResolved.GameOver.IsSome then
                            let cleared = discardWindowContinuation afterResolved

                            Ok
                                { cleared with
                                    Chain = Chain.Empty
                                    PendingResolution = None
                                    AnsweringPlayer = cleared.PlayerTurn }
                        else
                            match afterResolved.PendingResolution with
                            | Some (CardInput _) -> Ok afterResolved
                            | Some (FastActionWindow _)
                            | None -> loop afterResolved

        loop state

    /// <summary>
    /// After a new chain link: opponent-of-activator window, then activator, then LIFO resolve.
    /// </summary>
    let afterChainLinkDeclaredWith
        (foldEvents: GameState -> Events -> Result<GameState, DuelError>)
        (afterChain: GameState -> Result<GameState, DuelError>)
        (state: GameState)
        : Result<GameState, DuelError> =
        match List.tryLast state.Chain.Links with
        | None -> afterChain (idle state)
        | Some (cardId, _) ->
            match controllerOf state cardId with
            | None -> afterChain (idle state)
            | Some activator ->
                let opponent = opponentOf activator

                let resolveThenAfter (s: GameState) =
                    resolveLIFO foldEvents afterChain s

                let openActivatorWindow (s: GameState) =
                    openWindow s (kindForPlayer s activator) afterChain resolveThenAfter

                openWindow state (kindForPlayer state opponent) afterChain openActivatorWindow

    /// <summary>
    /// Opportunity pair: turn-player window, then non-turn-player window, then <paramref name="onPassClose"/>.
    /// Activate uses <paramref name="afterChain"/> (typically the Main Phase M2 checkpoint).
    /// </summary>
    let openOpportunityWindow
        (state: GameState)
        (afterChain: GameState -> Result<GameState, DuelError>)
        (onPassClose: GameState -> Result<GameState, DuelError>)
        : Result<GameState, DuelError> =
        let openOpponentWindow (s: GameState) =
            openWindow s OpponentFast afterChain onPassClose

        openWindow state TurnPlayerFast afterChain openOpponentWindow

    /// <summary>
    /// Main Phase machine M2→M3→M4→M1 (also used when leave-phase Activate cancels the commit).
    /// M2: if an open chain remains, continue chain build/resolve with afterChain = M2; else open M3/M4.
    /// M3/M4: TP then NTP fast windows (auto-skip empties). Pass on M4 → idle M1.
    /// </summary>
    let rec enterM2
        (foldEvents: GameState -> Events -> Result<GameState, DuelError>)
        (state: GameState)
        : Result<GameState, DuelError> =
        if state.GameOver.IsSome then
            Ok (idle state)
        else
            match state.PendingResolution with
            | Some (CardInput _)
            | Some (FastActionWindow _) -> Ok state
            | None ->
                if not state.Chain.IsEmpty then
                    afterChainLinkDeclaredWith foldEvents (enterM2 foldEvents) state
                else
                    openOpportunityWindow state (enterM2 foldEvents) (fun s -> Ok (idle s))

    /// <summary>
    /// End Phase Ep1→Ep2→Ep3: drain chain / triggers at Ep1, then TP/NTP fast windows.
    /// Activate returns to Ep1; both Pass → <paramref name="onEpComplete"/> (TurnEnded + draw path).
    /// </summary>
    let rec enterEp1
        (foldEvents: GameState -> Events -> Result<GameState, DuelError>)
        (onEpComplete: GameState -> Result<GameState, DuelError>)
        (state: GameState)
        : Result<GameState, DuelError> =
        if state.GameOver.IsSome then
            Ok (idle state)
        else
            match state.PendingResolution with
            | Some (CardInput _)
            | Some (FastActionWindow _) -> Ok state
            | None ->
                if not state.Chain.IsEmpty then
                    afterChainLinkDeclaredWith foldEvents (enterEp1 foldEvents onEpComplete) state
                else
                    openOpportunityWindow state (enterEp1 foldEvents onEpComplete) onEpComplete

    /// <summary>
    /// Draw Phase D1→D2: TP then NTP fast windows. Activate returns to D1; both Pass → <paramref name="onDComplete"/>.
    /// </summary>
    let rec enterD1
        (foldEvents: GameState -> Events -> Result<GameState, DuelError>)
        (onDComplete: GameState -> Result<GameState, DuelError>)
        (state: GameState)
        : Result<GameState, DuelError> =
        if state.GameOver.IsSome then
            Ok (idle state)
        else
            match state.PendingResolution with
            | Some (CardInput _)
            | Some (FastActionWindow _) -> Ok state
            | None ->
                if not state.Chain.IsEmpty then
                    afterChainLinkDeclaredWith foldEvents (enterD1 foldEvents onDComplete) state
                else
                    openOpportunityWindow state (enterD1 foldEvents onDComplete) onDComplete

    /// <summary>
    /// Battle Start BS1→BS2: TP then NTP fast windows. Both Pass → <paramref name="onBsComplete"/> (idle Battle Step).
    /// </summary>
    let rec enterBs1
        (foldEvents: GameState -> Events -> Result<GameState, DuelError>)
        (onBsComplete: GameState -> Result<GameState, DuelError>)
        (state: GameState)
        : Result<GameState, DuelError> =
        if state.GameOver.IsSome then
            Ok (idle state)
        else
            match state.PendingResolution with
            | Some (CardInput _)
            | Some (FastActionWindow _) -> Ok state
            | None ->
                if not state.Chain.IsEmpty then
                    afterChainLinkDeclaredWith foldEvents (enterBs1 foldEvents onBsComplete) state
                else
                    openOpportunityWindow state (enterBs1 foldEvents onBsComplete) onBsComplete

    /// <summary>
    /// Battle Step BB2→BB3 after attack declaration. Both Pass → <paramref name="onBbComplete"/> (damage pipeline).
    /// </summary>
    let rec enterBb2
        (foldEvents: GameState -> Events -> Result<GameState, DuelError>)
        (onBbComplete: GameState -> Result<GameState, DuelError>)
        (state: GameState)
        : Result<GameState, DuelError> =
        if state.GameOver.IsSome then
            Ok (idle state)
        else
            match state.PendingResolution with
            | Some (CardInput _)
            | Some (FastActionWindow _) -> Ok state
            | None ->
                if not state.Chain.IsEmpty then
                    afterChainLinkDeclaredWith foldEvents (enterBb2 foldEvents onBbComplete) state
                else
                    openOpportunityWindow state (enterBb2 foldEvents onBbComplete) onBbComplete

    /// <summary>
    /// Battle End BES1→BES2. Both Pass → <paramref name="onBesComplete"/> (Main Phase 2 or End Phase flow).
    /// </summary>
    let rec enterBes1
        (foldEvents: GameState -> Events -> Result<GameState, DuelError>)
        (onBesComplete: GameState -> Result<GameState, DuelError>)
        (state: GameState)
        : Result<GameState, DuelError> =
        if state.GameOver.IsSome then
            Ok (idle state)
        else
            match state.PendingResolution with
            | Some (CardInput _)
            | Some (FastActionWindow _) -> Ok state
            | None ->
                if not state.Chain.IsEmpty then
                    afterChainLinkDeclaredWith foldEvents (enterBes1 foldEvents onBesComplete) state
                else
                    openOpportunityWindow state (enterBes1 foldEvents onBesComplete) onBesComplete

    /// <summary>
    /// After a new chain link. Uses the surrounding window's afterChain when present;
    /// otherwise Main Phase resumes at M2, and other phases idle.
    /// </summary>
    let afterChainLinkDeclared
        (foldEvents: GameState -> Events -> Result<GameState, DuelError>)
        (state: GameState)
        : Result<GameState, DuelError> =
        let afterChain =
            match state.PendingResolution with
            | Some (FastActionWindow (_, _, afterChain, _)) -> afterChain
            | Some (CardInput _)
            | None ->
                if isMainPhase state then
                    enterM2 foldEvents
                else
                    fun s -> Ok (idle s)

        afterChainLinkDeclaredWith foldEvents afterChain state

    /// <summary>One Pass yields: run this window's <c>onPassClose</c> (next window, resolve, or commit).</summary>
    let handlePass (_foldEvents: GameState -> Events -> Result<GameState, DuelError>) (state: GameState) : Result<GameState, DuelError> =
        match state.PendingResolution with
        | Some (FastActionWindow (_, _, _, onPassClose)) -> onPassClose (idle state)
        | _ -> Ok state

    let isFaceUpSpellOrTrap (state: GameState) (cardId: CardId) : bool =
        match BoardQueries.findCardLocation (boardOf state) cardId with
        | Some (BoardQueries.OnField (player, FieldZone.SpellTrapZone index)) ->
            match (PlayerPair.get player state.Zones).SpellTrapZones.[index] with
            | Some { Position = FaceUp; Card = card } ->
                match card.info with
                | CardInfo.Spell _
                | CardInfo.Trap _ -> true
                | CardInfo.Monster _ -> false
            | _ -> false
        | Some (BoardQueries.OnField (player, FieldSpellZone)) ->
            match (PlayerPair.get player state.Zones).FieldZone with
            | Some { Position = FaceUp; Card = card } ->
                match card.info with
                | CardInfo.Spell _
                | CardInfo.Trap _ -> true
                | CardInfo.Monster _ -> false
            | _ -> false
        | _ -> false
