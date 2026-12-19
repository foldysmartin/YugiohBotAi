namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>
/// Pure chain and fast-action window control. Window scratch lives on
/// <see cref="F:YugiohBot.Duel.PendingResolution.FastActionWindow"/>.
/// </summary>
module internal ChainController =

    /// <summary>
    /// What chain and window control needs from the rest of the engine: the event fold, and the
    /// activation a fast window's continuation runs when the answering player picks an Activate.
    /// </summary>
    type ChainHooks = {
        FoldEvents: GameState -> Events -> Result<GameState, DuelError>
        Activate: CardId -> GameState -> Result<GameState, DuelError>
    }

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

    let private kindForPlayer (state: GameState) (player: PlayerId) : WindowKind =
        if player = state.PlayerTurn then
            TurnPlayerFast
        else
            OpponentFast

    /// <summary>
    /// The window's choice continuation, mirroring <c>CardInput</c>: Pass yields priority
    /// (<paramref name="onPassClose"/> from the idle supplied state); Activate runs the activation
    /// against the supplied state, which still holds this window so the new link finds its afterChain.
    /// </summary>
    let private windowContinuation
        (hooks: ChainHooks)
        (onPassClose: GameState -> Result<GameState, DuelError>)
        (supplied: GameState)
        (action: Action)
        : Result<GameState, DuelError> =
        match action with
        | Pass -> onPassClose (idle supplied)
        | Activate cardId -> hooks.Activate cardId supplied
        | _ -> Error (ActionNotAvailable action)

    /// <summary>
    /// Open a fast window for <paramref name="kind"/>. If that player has no Activates, immediately take Pass
    /// (<paramref name="onPassClose"/>).
    /// </summary>
    let private openWindow
        (hooks: ChainHooks)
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
            Ok
                { state with
                    AnsweringPlayer = answering
                    PendingResolution =
                        Some (
                            FastActionWindow (
                                kind,
                                Pass :: activates,
                                afterChain,
                                windowContinuation hooks onPassClose
                            )
                        ) }

    /// <summary>Resolve chain links last-in-first-out. Aborts remaining links when GameOver is set.</summary>
    let resolveLIFO
        (hooks: ChainHooks)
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

                match hooks.FoldEvents stateForResolve resolveEvents with
                | Error e -> Error e
                | Ok afterEvents ->
                    // Re-attach a placeholder link so Resolved changes Board.Chain (and history),
                    // while pause closures already captured the dropped-chain state above.
                    let stateForResolved =
                        { afterEvents with
                            Chain = Chain.FromLinks (afterEvents.Chain.Links @ [ cardId, fun _ -> [] ]) }

                    match hooks.FoldEvents stateForResolved [ Resolved cardId ] with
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
        (hooks: ChainHooks)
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
                    resolveLIFO hooks afterChain s

                let openActivatorWindow (s: GameState) =
                    openWindow hooks s (kindForPlayer s activator) afterChain resolveThenAfter

                openWindow hooks state (kindForPlayer state opponent) afterChain openActivatorWindow

    /// <summary>
    /// Opportunity pair: turn-player window, then non-turn-player window, then <paramref name="onPassClose"/>.
    /// Activate uses <paramref name="afterChain"/> (typically the Main Phase M2 checkpoint).
    /// </summary>
    let openOpportunityWindow
        (hooks: ChainHooks)
        (state: GameState)
        (afterChain: GameState -> Result<GameState, DuelError>)
        (onPassClose: GameState -> Result<GameState, DuelError>)
        : Result<GameState, DuelError> =
        let openOpponentWindow (s: GameState) =
            openWindow hooks s OpponentFast afterChain onPassClose

        openWindow hooks state TurnPlayerFast afterChain openOpponentWindow

    /// <summary>
    /// Main Phase machine M2→M3→M4→M1 (also used when leave-phase Activate cancels the commit).
    /// M2: if an open chain remains, continue chain build/resolve with afterChain = M2; else open M3/M4.
    /// M3/M4: TP then NTP fast windows (auto-skip empties). Pass on M4 → idle M1.
    /// </summary>
    let rec enterM2
        (hooks: ChainHooks)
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
                    afterChainLinkDeclaredWith hooks (enterM2 hooks) state
                else
                    openOpportunityWindow hooks state (enterM2 hooks) (fun s -> Ok (idle s))

    /// <summary>
    /// End Phase Ep1→Ep2→Ep3: drain chain / triggers at Ep1, then TP/NTP fast windows.
    /// Activate returns to Ep1; both Pass → <paramref name="onEpComplete"/> (TurnEnded + draw path).
    /// </summary>
    let rec enterEp1
        (hooks: ChainHooks)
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
                    afterChainLinkDeclaredWith hooks (enterEp1 hooks onEpComplete) state
                else
                    openOpportunityWindow hooks state (enterEp1 hooks onEpComplete) onEpComplete

    /// <summary>
    /// Draw Phase D1→D2: TP then NTP fast windows. Activate returns to D1; both Pass → <paramref name="onDComplete"/>.
    /// </summary>
    let rec enterD1
        (hooks: ChainHooks)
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
                    afterChainLinkDeclaredWith hooks (enterD1 hooks onDComplete) state
                else
                    openOpportunityWindow hooks state (enterD1 hooks onDComplete) onDComplete

    /// <summary>
    /// Battle Start BS1→BS2: TP then NTP fast windows. Both Pass → <paramref name="onBsComplete"/> (idle Battle Step).
    /// </summary>
    let rec enterBs1
        (hooks: ChainHooks)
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
                    afterChainLinkDeclaredWith hooks (enterBs1 hooks onBsComplete) state
                else
                    openOpportunityWindow hooks state (enterBs1 hooks onBsComplete) onBsComplete

    /// <summary>
    /// Battle Step BB2→BB3 after attack declaration. Both Pass → <paramref name="onBbComplete"/> (damage pipeline).
    /// </summary>
    let rec enterBb2
        (hooks: ChainHooks)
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
                    afterChainLinkDeclaredWith hooks (enterBb2 hooks onBbComplete) state
                else
                    openOpportunityWindow hooks state (enterBb2 hooks onBbComplete) onBbComplete

    /// <summary>
    /// Battle End BES1→BES2. Both Pass → <paramref name="onBesComplete"/> (Main Phase 2 or End Phase flow).
    /// </summary>
    let rec enterBes1
        (hooks: ChainHooks)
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
                    afterChainLinkDeclaredWith hooks (enterBes1 hooks onBesComplete) state
                else
                    openOpportunityWindow hooks state (enterBes1 hooks onBesComplete) onBesComplete

    /// <summary>
    /// After a new chain link. Uses the surrounding window's afterChain when present;
    /// otherwise Main Phase resumes at M2, and other phases idle.
    /// </summary>
    let afterChainLinkDeclared
        (hooks: ChainHooks)
        (state: GameState)
        : Result<GameState, DuelError> =
        let afterChain =
            match state.PendingResolution with
            | Some (FastActionWindow (_, _, afterChain, _)) -> afterChain
            | Some (CardInput _)
            | None ->
                if isMainPhase state then
                    enterM2 hooks
                else
                    fun s -> Ok (idle s)

        afterChainLinkDeclaredWith hooks afterChain state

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
