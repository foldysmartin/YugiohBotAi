namespace YugiohBot.CardEffects

module internal EquipBaseImpl =

    open YugiohBot.Duel

    let createBaseEquipSpell (name: string) : Card =
        let notAMonster (cardId: CardId) = Error (NotAMonster cardId)

        let eligibleMonstersOnField (state: GameState) =
            BuffBehaviourCore.eligibleMonstersOnField state (fun _ -> true)

        let faceUpEligibleMonsters (state: GameState) =
            BuffBehaviourCore.faceUpMonstersOnField state

        let hasEmptySpellTrapZone (state: GameState) =
            GameQueries.emptySpellTrapZoneIndices (GameQueries.playerTurnZones state)
            |> List.isEmpty
            |> not

        let canActivateEquip (card: Card) (state: GameState) =
            if not (GameQueries.isMainPhase state) then
                false
            elif faceUpEligibleMonsters state |> List.isEmpty then
                false
            else
                match GameQueries.findCardLocation state card.id with
                | OnField (player, (FieldZone.SpellTrapZone _ | FieldSpellZone)) when player = GameQueries.playerTurn state ->
                    true
                | InHand player when player = GameQueries.playerTurn state -> hasEmptySpellTrapZone state
                | _ -> false

        let canSetEquip (card: Card) (state: GameState) =
            if not (GameQueries.isMainPhase state) then
                false
            else
                match card.info with
                | CardInfo.Spell (_, SpellType.Equip) -> hasEmptySpellTrapZone state
                | _ -> false

        let continueWith (activationState: GameState) (card: Card) (action: GameAction) : Result<ActionResolution, GameError> =
            let isValidTarget (monsterCardId: CardId) =
                match GameQueries.findFieldMonsterByCardId activationState monsterCardId with
                | Some (_, _, fieldMonster) -> FiltersImpl.faceUp fieldMonster
                | None -> false

            match action with
            | SelectTarget (Target.Card monsterCardId) when isValidTarget monsterCardId ->
                Ok (
                    ActionResolution.Resolved [
                        Activated card.id
                        Equipped (card.id, monsterCardId)
                    ]
                )
            | SelectTarget (Target.Card monsterCardId) -> Error (InvalidSelectTarget (Target.Card monsterCardId))
            | other -> Error (ActionNotAvailable other)

        let activate (state: GameState) (card: Card) : Result<ActionResolution, GameError> =
            let choices =
                faceUpEligibleMonsters state
                |> List.map (fun fieldMonster -> SelectTarget (Target.Card fieldMonster.Card.id))

            Ok (
                ActionResolution.AwaitingInput (
                    [],
                    choices,
                    continueWith state card
                )
            )

        let onDestroyed (state: GameState) (card: Card) : ActionResolution =
            let monstersWithEquipMods =
                eligibleMonstersOnField state
                |> BuffBehaviourCore.monstersWithModificationsFrom card.id

            if List.isEmpty monstersWithEquipMods then
                SpellCards.defaultOnDestroyed state card
            else
                ActionResolution.Resolved (
                    BuffBehaviourCore.removalEventsForSource card.id monstersWithEquipMods
                )

        let continuousEffect (state: GameState) (event: GameEvent) (card: Card) : ActionResolution =
            match event with
            | Destroyed monsterCardId ->
                match GameQueries.equippedTo state card.id with
                | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                    ActionResolution.Resolved [
                        ModificationRemoved (monsterCardId, card.id)
                        Destroyed card.id
                    ]
                | _ -> ActionResolution.Resolved []
            | _ -> ActionResolution.Resolved []

        CardSelfRef.build (fun self ->
            {
                id = System.Guid.NewGuid()
                info = CardInfo.Spell (name, SpellType.Equip)
                canNormalSummon = fun _ -> false
                canNormalSet = fun _ -> false
                canFlipSummon = fun _ -> false
                canChangePosition = fun _ -> false
                canAttack = fun _ -> false
                canActivate = fun state -> canActivateEquip (self ()) state
                canSetSpellTrap = fun state -> canSetEquip (self ()) state
                normalSummon = fun _ -> notAMonster (self ()).id
                normalSet = fun _ -> notAMonster (self ()).id
                flipSummon = fun _ -> notAMonster (self ()).id
                changePosition = fun _ -> notAMonster (self ()).id
                resolveFlip = fun _ -> Ok (ActionResolution.Resolved [])
                resolveChangeToAttack = fun _ -> Ok (ActionResolution.Resolved [])
                resolveChangeToDefense = fun _ -> Ok (ActionResolution.Resolved [])
                activate = fun state -> activate state (self ())
                onDestroyed = fun state -> onDestroyed state (self ())
                onTributed = fun state -> SpellCards.defaultOnTributed state (self ())
                continuousEffect = fun state event -> continuousEffect state event (self ())
            }
        )
