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

    let normalSpellCard
        (name: string)
        (activate: GameState -> Card -> Result<ActionResolution, GameError>)
        (onDestroyed: GameState -> Card -> ActionResolution)
        (continuousEffect: GameState -> GameEvent -> Card -> ActionResolution)
        : Card =
        let cardRef = ref Unchecked.defaultof<Card>

        cardRef :=
            {
                id = System.Guid.NewGuid()
                info = CardInfo.Spell (name, Normal)
                canNormalSummon = fun _ -> false
                canNormalSet = fun _ -> false
                canFlipSummon = fun _ -> false
                canChangePosition = fun _ -> false
                canAttack = fun _ -> false
                canActivate = fun state -> canActivateSpell !cardRef state
                canSetSpellTrap = fun state -> canSetSpell !cardRef state
                normalSummon = fun _ -> notAMonster (!cardRef).id
                normalSet = fun _ -> notAMonster (!cardRef).id
                flipSummon = fun _ -> notAMonster (!cardRef).id
                changePosition = fun _ -> notAMonster (!cardRef).id
                resolveFlip = fun _ -> Ok (ActionResolution.Resolved [])
                resolveChangeToAttack = fun _ -> Ok (ActionResolution.Resolved [])
                resolveChangeToDefense = fun _ -> Ok (ActionResolution.Resolved [])
                activate = fun state -> activate state !cardRef
                onDestroyed = fun state -> onDestroyed state !cardRef
                onTributed = fun state -> defaultOnTributed state !cardRef
                continuousEffect = fun state event -> continuousEffect state event !cardRef
            }

        !cardRef

    let fieldSpellCard
        (name: string)
        (activate: GameState -> Card -> Result<ActionResolution, GameError>)
        (onDestroyed: GameState -> Card -> ActionResolution)
        (continuousEffect: GameState -> GameEvent -> Card -> ActionResolution)
        : Card =
        let cardRef = ref Unchecked.defaultof<Card>

        cardRef :=
            {
                id = System.Guid.NewGuid()
                info = CardInfo.Spell (name, Field)
                canNormalSummon = fun _ -> false
                canNormalSet = fun _ -> false
                canFlipSummon = fun _ -> false
                canChangePosition = fun _ -> false
                canAttack = fun _ -> false
                canActivate = fun state -> canActivateSpell !cardRef state
                canSetSpellTrap = fun state -> canSetSpell !cardRef state
                normalSummon = fun _ -> notAMonster (!cardRef).id
                normalSet = fun _ -> notAMonster (!cardRef).id
                flipSummon = fun _ -> notAMonster (!cardRef).id
                changePosition = fun _ -> notAMonster (!cardRef).id
                resolveFlip = fun _ -> Ok (ActionResolution.Resolved [])
                resolveChangeToAttack = fun _ -> Ok (ActionResolution.Resolved [])
                resolveChangeToDefense = fun _ -> Ok (ActionResolution.Resolved [])
                activate = fun state -> activate state !cardRef
                onDestroyed = fun state -> onDestroyed state !cardRef
                onTributed = fun state -> defaultOnTributed state !cardRef
                continuousEffect = fun state event -> continuousEffect state event !cardRef
            }

        !cardRef

    let noContinuousEffect (_state: GameState) (_event: GameEvent) (_card: Card) : ActionResolution =
        ActionResolution.Resolved []
