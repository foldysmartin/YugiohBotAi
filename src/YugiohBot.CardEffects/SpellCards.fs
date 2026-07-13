namespace YugiohBot.CardEffects

module internal SpellCards =

    open YugiohBot.Duel

    let private notAMonster (cardId: CardId) = Error (NotAMonster cardId)

    let private canActivateSpell (card: Card) (state: GameState) =
        if not (GameQueries.isMainPhase state) then
            false
        else
            match GameQueries.findCardLocation state card.id with
            | OnField (player, (FieldZone.SpellTrapZone _ | FieldSpellZone)) when player = GameQueries.playerTurn state -> true
            | InHand player when player = GameQueries.playerTurn state ->
                match card.info with
                | CardInfo.Spell (_, Normal) | CardInfo.Spell (_, Equip) ->
                    GameQueries.emptySpellTrapZoneIndices (GameQueries.playerTurnZones state)
                    |> List.isEmpty
                    |> not
                | CardInfo.Spell (_, Field) -> true
                | _ -> false
            | _ -> false

    let private canSetSpell (card: Card) (state: GameState) =
        if not (GameQueries.isMainPhase state) then
            false
        else
            match card.info with
            | CardInfo.Spell (_, Normal) | CardInfo.Spell (_, Equip) ->
                GameQueries.emptySpellTrapZoneIndices (GameQueries.playerTurnZones state)
                |> List.isEmpty
                |> not
            | CardInfo.Spell (_, Field) -> true
            | _ -> false

    let defaultOnDestroyed (_state: GameState) (_card: Card) : ActionResolution =
        ActionResolution.Resolved []

    let defaultOnTributed (_state: GameState) (_card: Card) : ActionResolution =
        ActionResolution.Resolved []

    let private spellCard
        (spellType: SpellType)
        (name: string)
        (activate: GameState -> Card -> Result<ActionResolution, GameError>)
        (onDestroyed: GameState -> Card -> ActionResolution)
        (continuousEffect: GameState -> GameEvent -> Card -> ActionResolution)
        : Card =
        CardSelfRef.build (fun self ->
            {
                id = System.Guid.NewGuid()
                info = CardInfo.Spell (name, spellType)
                canNormalSummon = fun _ -> false
                canNormalSet = fun _ -> false
                canFlipSummon = fun _ -> false
                canChangePosition = fun _ -> false
                canAttack = fun _ -> false
                canActivate = fun state -> canActivateSpell (self ()) state
                canSetSpellTrap = fun state -> canSetSpell (self ()) state
                normalSummon = fun _ -> notAMonster (self ()).id
                normalSet = fun _ -> notAMonster (self ()).id
                flipSummon = fun _ -> notAMonster (self ()).id
                changePosition = fun _ -> notAMonster (self ()).id
                resolveFlip = fun _ -> Ok (ActionResolution.Resolved [])
                resolveChangeToAttack = fun _ -> Ok (ActionResolution.Resolved [])
                resolveChangeToDefense = fun _ -> Ok (ActionResolution.Resolved [])
                activate = fun state -> activate state (self ())
                onDestroyed = fun state -> onDestroyed state (self ())
                onTributed = fun state -> defaultOnTributed state (self ())
                continuousEffect = fun state event -> continuousEffect state event (self ())
            }
        )

    let normalSpellCard
        (name: string)
        (activate: GameState -> Card -> Result<ActionResolution, GameError>)
        (onDestroyed: GameState -> Card -> ActionResolution)
        (continuousEffect: GameState -> GameEvent -> Card -> ActionResolution)
        : Card =
        spellCard Normal name activate onDestroyed continuousEffect

    let fieldSpellCard
        (name: string)
        (activate: GameState -> Card -> Result<ActionResolution, GameError>)
        (onDestroyed: GameState -> Card -> ActionResolution)
        (continuousEffect: GameState -> GameEvent -> Card -> ActionResolution)
        : Card =
        spellCard Field name activate onDestroyed continuousEffect

    let noContinuousEffect (_state: GameState) (_event: GameEvent) (_card: Card) : ActionResolution =
        ActionResolution.Resolved []
