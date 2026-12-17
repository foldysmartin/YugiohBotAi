namespace YugiohBot.CardEffects

module internal SpellCards =

    open YugiohBot.Board

    open YugiohBot.Duel
    let private canActivateSpell (card: Card) (state: Board.BoardState) =
        if not (List.isEmpty state.Chain) then
            false
        elif not (BoardQueries.isMainPhase state) then
            false
        else
            match BoardQueries.findCardLocation state card.Data.id with
            | Some (BoardQueries.OnField (player, (FieldZone.SpellTrapZone _ | FieldSpellZone))) when player = BoardQueries.playerTurn state -> true
            | Some (BoardQueries.InHand player) when player = BoardQueries.playerTurn state ->
                match card.Data.info with
                | CardInfo.Spell (_, SpellType.Normal) | CardInfo.Spell (_, SpellType.Equip) ->
                    (BoardQueries.playerTurnZones state).SpellTrapZones
                    |> ZoneRow.emptyIndices
                    |> List.isEmpty
                    |> not
                | CardInfo.Spell (_, SpellType.Field) -> true
                | _ -> false
            | _ -> false

    let private canSetSpell (card: Card) (state: Board.BoardState) =
        if not (BoardQueries.isMainPhase state) then
            false
        else
            match card.Data.info with
            | CardInfo.Spell (_, SpellType.Normal) | CardInfo.Spell (_, SpellType.Equip) ->
                (BoardQueries.playerTurnZones state).SpellTrapZones
                |> ZoneRow.emptyIndices
                |> List.isEmpty
                |> not
            | CardInfo.Spell (_, SpellType.Field) -> true
            | _ -> false

    let defaultTriggerEffect (_state: Board.BoardState) (_event: Event) (_card: Card) : ActionResolution =
        ActionResolution.Resolvable (fun _ -> [])

    let noContinuousEffect (_state: Board.BoardState) (_card: Card) : ActionResolution =
        ActionResolution.Resolvable (fun _ -> [])

    let private spellCard
        (spellType: SpellType)
        (name: string)
        (triggerEffect: Board.BoardState -> Event -> Card -> ActionResolution)
        (continuousEffect: Board.BoardState -> Card -> ActionResolution)
        : Card =
        CardSelfRef.build (fun self ->
            {
                Data =
                    {
                        id = System.Guid.NewGuid()
                        info = CardInfo.Spell (name, spellType)
                    }
                Effects =
                    {
                        canNormalSummon = fun _ -> false
                        canSet = fun state -> canSetSpell (self ()) state
                        canAttack = fun _ -> false
                        canActivate = fun state -> canActivateSpell (self ()) state
                        canSpecialSummon = fun _ -> false
                        specialSummonTributes = fun _ -> []
                        triggerEffect = fun state event -> triggerEffect state event (self ())
                        continuousEffect = fun state -> continuousEffect state (self ())
                    }
            }
        )

    let normalSpellCard
        (name: string)
        (triggerEffect: Board.BoardState -> Event -> Card -> ActionResolution)
        (continuousEffect: Board.BoardState -> Card -> ActionResolution)
        : Card =
        spellCard SpellType.Normal name triggerEffect continuousEffect

    let fieldSpellCard
        (name: string)
        (triggerEffect: Board.BoardState -> Event -> Card -> ActionResolution)
        (continuousEffect: Board.BoardState -> Card -> ActionResolution)
        : Card =
        spellCard SpellType.Field name triggerEffect continuousEffect

    let equipSpellCard
        (name: string)
        (triggerEffect: Board.BoardState -> Event -> Card -> ActionResolution)
        (continuousEffect: Board.BoardState -> Card -> ActionResolution)
        : Card =
        spellCard SpellType.Equip name triggerEffect continuousEffect
