namespace YugiohBot.CardEffects

module internal SpellCards =

    open YugiohBot.Board

    open YugiohBot.Duel
    let private canActivateSpell (card: Card) (state: GameState) =
        // Spell Speed 1: cannot extend a chain or activate inside a fast-action window.
        match state.PendingResolution with
        | Some (FastActionWindow _) -> false
        | Some (CardInput _)
        | None ->
            if not state.Chain.IsEmpty then
                false
            elif not (GameQueries.isMainPhaseFromGameState state) then
                false
            else
                match GameQueries.findCardLocationFromGameState state card.id with
                | OnField (player, (FieldZone.SpellTrapZone _ | FieldSpellZone)) when player = GameQueries.playerTurnFromGameState state -> true
                | InHand player when player = GameQueries.playerTurnFromGameState state ->
                    match card.info with
                    | CardInfo.Spell (_, SpellType.Normal) | CardInfo.Spell (_, SpellType.Equip) ->
                        GameQueries.emptySpellTrapZoneIndices (GameQueries.playerTurnZonesFromGameState state)
                        |> List.isEmpty
                        |> not
                    | CardInfo.Spell (_, SpellType.Field) -> true
                    | _ -> false
                | _ -> false

    let private canSetSpell (card: Card) (state: GameState) =
        if not (GameQueries.isMainPhaseFromGameState state) then
            false
        else
            match card.info with
            | CardInfo.Spell (_, SpellType.Normal) | CardInfo.Spell (_, SpellType.Equip) ->
                GameQueries.emptySpellTrapZoneIndices (GameQueries.playerTurnZonesFromGameState state)
                |> List.isEmpty
                |> not
            | CardInfo.Spell (_, SpellType.Field) -> true
            | _ -> false

    let defaultTriggerEffect (_state: GameState) (_event: GameEvent) (_card: Card) : ActionResolution =
        ActionResolution.Resolvable (fun _ -> [])

    let noContinuousEffect (_state: GameState) (_card: Card) : ActionResolution =
        ActionResolution.Resolvable (fun _ -> [])

    let private spellCard
        (spellType: SpellType)
        (name: string)
        (triggerEffect: GameState -> GameEvent -> Card -> ActionResolution)
        (continuousEffect: GameState -> Card -> ActionResolution)
        : Card =
        CardSelfRef.build (fun self ->
            {
                id = System.Guid.NewGuid()
                info = CardInfo.Spell (name, spellType)
                canNormalSummon = fun _ -> false
                canSet = fun state -> canSetSpell (self ()) state
                canAttack = fun _ -> false
                canActivate = fun state -> canActivateSpell (self ()) state
                canSpecialSummon = fun _ -> false
                specialSummonTributes = fun _ -> []
                triggerEffect = fun state event -> triggerEffect state event (self ())
                continuousEffect = fun state -> continuousEffect state (self ())
            }
        )

    let normalSpellCard
        (name: string)
        (triggerEffect: GameState -> GameEvent -> Card -> ActionResolution)
        (continuousEffect: GameState -> Card -> ActionResolution)
        : Card =
        spellCard SpellType.Normal name triggerEffect continuousEffect

    let fieldSpellCard
        (name: string)
        (triggerEffect: GameState -> GameEvent -> Card -> ActionResolution)
        (continuousEffect: GameState -> Card -> ActionResolution)
        : Card =
        spellCard SpellType.Field name triggerEffect continuousEffect
