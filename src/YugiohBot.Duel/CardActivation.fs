namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>
/// Card activation and card-apply results on <see cref="T:YugiohBot.Duel.GameState"/>: shared by a
/// main-phase Activate and a fast window's Activate choice, so both run the same pipeline.
/// </summary>
module internal CardActivation =

    /// <summary>Event fold and window control (<c>Chain</c>) plus the battle damage resume (<c>Battle</c>).</summary>
    type Hooks = {
        Chain: ChainController.ChainHooks
        Battle: BattlePipeline.Hooks
    }

    let private opponentOf = DuelStateAccess.opponent

    let private boardOf (state: GameState) =
        DuelStateAccess.boardOfGameState state

    let spellTypeOf (card: Card) =
        match card.Data.info with
        | CardInfo.Spell (_, spellType) -> Some spellType
        | _ -> None

    let private findCardOnField (state: GameState) (cardId: CardId) : Card option =
        let dataOpt =
            match BoardQueries.findCardLocation (boardOf state) cardId with
            | Some (BoardQueries.OnField (player, FieldZone.MonsterZone zoneIndex)) ->
                (PlayerPair.get player state.Zones).MonsterZones.[zoneIndex] |> Option.map (fun monster -> monster.Card)
            | Some (BoardQueries.OnField (player, FieldZone.SpellTrapZone zoneIndex)) ->
                (PlayerPair.get player state.Zones).SpellTrapZones.[zoneIndex] |> Option.map (fun spellTrap -> spellTrap.Card)
            | Some (BoardQueries.OnField (player, FieldSpellZone)) ->
                (PlayerPair.get player state.Zones).FieldZone |> Option.map (fun fieldSpell -> fieldSpell.Card)
            | _ -> None

        dataOpt |> Option.bind (CardDataProjection.tryGetCard state.Effects)

    let private resolveActivateFromHandIntoSpellTrapZone (cardId: CardId) (player: PlayerId) (emptyZoneIndices: int list) : Result<ActionResolution, DuelError> =
        ZoneSelection.resolveEmptyZones
            emptyZoneIndices
            NoEmptySpellTrapZone
            Target.SpellTrapZone
            (fun zoneIndex -> [ Activated (cardId, FieldZone.SpellTrapZone zoneIndex, player) ])

    let private fieldSpellReplacementDestroyEvents (state: GameState) : Event list =
        let player = state.PlayerTurn
        let opponent = opponentOf player

        [
            match (PlayerPair.get player state.Zones).FieldZone with
            | Some { Card = card } -> yield Destroyed card.id
            | None -> ()

            match (PlayerPair.get opponent state.Zones).FieldZone with
            | Some { Position = FaceUp; Card = card } -> yield Destroyed card.id
            | _ -> ()
        ]

    let private resolveActivateFieldSpellFromHand (state: GameState) (cardId: CardId) : Result<ActionResolution, DuelError> =
        let player = state.PlayerTurn

        Ok (
            ActionResolution.Resolvable (fun _ -> (
                fieldSpellReplacementDestroyEvents state
                @ [ Activated (cardId, FieldSpellZone, player) ]
            ))
        )

    let private activateFromFieldEvents (state: GameState) (card: Card) (player: PlayerId) (zone: FieldZone) : Result<Events, DuelError> =
        let zones = state.Zones

        if player <> state.AnsweringPlayer then
            Error (CardNotOnField card.Data.id)
        else
            match zone with
            | FieldZone.SpellTrapZone zoneIndex ->
                match (PlayerPair.get player zones).SpellTrapZones.[zoneIndex] with
                | None -> Error (CardNotOnField card.Data.id)
                | Some { Position = FaceUp } -> Error (CardAlreadyFaceUp card.Data.id)
                | Some { Position = FaceDown } ->
                    Ok [ Activated (card.Data.id, FieldZone.SpellTrapZone zoneIndex, player) ]
            | FieldSpellZone ->
                match (PlayerPair.get player zones).FieldZone with
                | None -> Error (CardNotOnField card.Data.id)
                | Some { Position = FaceUp } -> Error (CardAlreadyFaceUp card.Data.id)
                | Some { Position = FaceDown } ->
                    let opponent = opponentOf player

                    let destroyEvents =
                        match (PlayerPair.get opponent zones).FieldZone with
                        | Some { Position = FaceUp; Card = oppCard } -> [ Destroyed oppCard.id ]
                        | _ -> []

                    Ok (destroyEvents @ [ Activated (card.Data.id, FieldSpellZone, player) ])
            | FieldZone.MonsterZone _ -> Error (CardNotOnField card.Data.id)

    /// <summary>Idle after a main action: resume at M2 unless the duel ended or something paused.</summary>
    let private resumeAfterMainAction (hooks: Hooks) (state: GameState) : Result<GameState, DuelError> =
        if state.GameOver.IsSome || state.PendingResolution.IsSome then
            Ok state
        else
            ChainController.enterM2 hooks.Chain state

    /// <summary>
    /// Apply a card's resolution: pause as <c>CardInput</c>, declare a chain link for a face-up
    /// spell or trap, or fold the events. An open fast window stays pending so the new link reads
    /// its afterChain.
    /// </summary>
    let rec handleCardApplyResult
        (hooks: Hooks)
        (sourceCardId: CardId)
        (state: GameState)
        (result: Result<ActionResolution, DuelError>)
        : Result<GameState, DuelError> =
        match result with
        | Error error -> Error error
        | Ok (ActionResolution.AwaitingInput (choices, continueWith)) ->
            let resume (supplied: GameState) (action: Action) =
                // Recurse on the caller's state so a determinized world sampled during the pause survives.
                continueWith action
                |> Result.bind (fun resolution -> handleCardApplyResult hooks sourceCardId supplied (Ok resolution))

            Ok { state with PendingResolution = Some (CardInput (sourceCardId, choices, resume)) }
        | Ok (ActionResolution.Resolvable resolve) ->
            let stateAfterContinue =
                match state.PendingResolution with
                | Some (FastActionWindow _) -> state
                | Some (CardInput _)
                | None -> { state with PendingResolution = None }

            let afterResolve =
                if ChainController.isFaceUpSpellOrTrap stateAfterContinue sourceCardId then
                    ChainController.registerActivation stateAfterContinue sourceCardId resolve
                    |> ChainController.afterChainLinkDeclared hooks.Chain
                else
                    hooks.Chain.FoldEvents stateAfterContinue (resolve (boardOf stateAfterContinue))

            afterResolve
            |> Result.bind (BattlePipeline.tryResumeBattleDamage hooks.Battle)
            |> Result.bind (resumeAfterMainAction hooks)

    let private activateFromHand (hooks: Hooks) (state: GameState) (player: PlayerId) (cardId: CardId) : Result<GameState, DuelError> =
        let zones = PlayerPair.get player state.Zones

        match zones.Hand |> List.tryFind (fun card -> card.id = cardId) with
        | None -> Error (CardNotInHand cardId)
        | Some handCardData ->
            let handCard = CardDataProjection.requireCard state.Effects handCardData

            if not (handCard.Effects.canActivate (boardOf state)) then
                Error (CannotActivate cardId)
            else
                match spellTypeOf handCard with
                | Some SpellType.Field ->
                    resolveActivateFieldSpellFromHand state cardId
                    |> handleCardApplyResult hooks cardId state
                | Some SpellType.Normal | Some SpellType.Equip | None ->
                    resolveActivateFromHandIntoSpellTrapZone cardId player (BoardQueries.emptySpellTrapZoneIndices zones)
                    |> handleCardApplyResult hooks cardId state

    let private activateFromField (hooks: Hooks) (state: GameState) (player: PlayerId) (zone: FieldZone) (cardId: CardId) : Result<GameState, DuelError> =
        match findCardOnField state cardId with
        | None -> Error (CardNotOnField cardId)
        | Some fieldCard ->
            if not (fieldCard.Effects.canActivate (boardOf state)) then
                Error (CannotActivate cardId)
            else
                activateFromFieldEvents state fieldCard player zone
                |> Result.bind (fun events ->
                    handleCardApplyResult hooks cardId state (Ok (ActionResolution.Resolvable (fun _ -> events))))

    /// <summary>Activate <paramref name="cardId"/> from hand (turn player) or from the field.</summary>
    let activate (hooks: Hooks) (cardId: CardId) (state: GameState) : Result<GameState, DuelError> =
        match BoardQueries.findCardLocation (boardOf state) cardId with
        | Some (BoardQueries.InHand player) when player = state.PlayerTurn ->
            activateFromHand hooks state player cardId
        | Some (BoardQueries.OnField (player, zone)) ->
            activateFromField hooks state player zone cardId
        | _ -> Error (CardNotOnField cardId)
