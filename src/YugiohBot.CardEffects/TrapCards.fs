namespace YugiohBot.CardEffects

module internal TrapCards =

    open YugiohBot.Board

    open YugiohBot.Duel
    let private opponentOf = function
        | Player1 -> Player2
        | Player2 -> Player1

    let private setOnTurnAllowsActivation (state: Board.BoardState) (setOnTurn: int option) =
        match setOnTurn with
        | Some setTurn -> state.TurnNumber > setTurn
        | None -> false

    let private faceDownSpellTrapFor
        (state: Board.BoardState)
        (player: PlayerId)
        (cardId: CardId)
        : Board.FieldSpellTrap option =
        (PlayerPair.get player state.Zones).SpellTrapZones
        |> List.tryPick (function
            | Some spellTrap when spellTrap.Card.id = cardId && spellTrap.Position = FaceDown ->
                Some spellTrap
            | _ -> None)

    let private canActivateTrap (card: Card) (state: Board.BoardState) =
        match BoardQueries.findCardLocation state card.Data.id with
        | Some (BoardQueries.InHand _) -> false
        | Some (BoardQueries.OnField (player, FieldZone.SpellTrapZone _)) ->
            match faceDownSpellTrapFor state player card.Data.id with
            | None -> false
            | Some spellTrap when not (setOnTurnAllowsActivation state spellTrap.SetOnTurn) ->
                false
            | Some _ -> true
        | _ -> false

    let private canSetTrap (card: Card) (state: Board.BoardState) =
        if not (BoardQueries.isMainPhase state) then
            false
        else
            match BoardQueries.findCardLocation state card.Data.id with
            | Some (BoardQueries.InHand player) when player = BoardQueries.playerTurn state ->
                BoardQueries.emptySpellTrapZoneIndices (BoardQueries.playerTurnZones state)
                |> List.isEmpty
                |> not
            | _ -> false

    let defaultTriggerEffect (_state: Board.BoardState) (_event: Event) (_card: Card) : ActionResolution =
        ActionResolution.Resolvable (fun _ -> [])

    let noContinuousEffect (_state: Board.BoardState) (_card: Card) : ActionResolution =
        ActionResolution.Resolvable (fun _ -> [])

    let normalTrapCard
        (name: string)
        (triggerEffect: Board.BoardState -> Event -> Card -> ActionResolution)
        (continuousEffect: Board.BoardState -> Card -> ActionResolution)
        : Card =
        CardSelfRef.build (fun self ->
            {
                Data =
                    {
                        id = System.Guid.NewGuid()
                        info = CardInfo.Trap (name, TrapType.Normal)
                    }
                Effects =
                    {
                        canNormalSummon = fun _ -> false
                        canSet = fun state -> canSetTrap (self ()) state
                        canAttack = fun _ -> false
                        canActivate = fun state -> canActivateTrap (self ()) state
                        canSpecialSummon = fun _ -> false
                        specialSummonTributes = fun _ -> []
                        triggerEffect = fun state event -> triggerEffect state event (self ())
                        continuousEffect = fun state -> continuousEffect state (self ())
                    }
            }
        )

    let controllerOf (state: Board.BoardState) (cardId: CardId) : PlayerId option =
        match BoardQueries.findCardLocation state cardId with
        | Some (BoardQueries.OnField (player, _)) -> Some player
        | Some (BoardQueries.InGraveyard player) -> Some player
        | Some (BoardQueries.InHand player) -> Some player
        | Some (BoardQueries.InDeck player) -> Some player
        | None -> None

    let opponentMonsterCount (state: Board.BoardState) (controller: PlayerId) : int =
        (PlayerPair.get (opponentOf controller) state.Zones).MonsterZones
        |> List.choose id
        |> List.length
