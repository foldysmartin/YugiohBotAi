namespace YugiohBot.CardEffects

module internal SpellDraftBuffImpl =

    open YugiohBot.Duel

    let private modificationSource = function
        | AttackIncrease (_, source)
        | AttackDecrease (_, source)
        | DefenseIncrease (_, source)
        | DefenseDecrease (_, source)
        | SwapAttackAndDefense source -> source

    let private monstersWithModificationsFrom (sourceCardId: CardId) (monsters: FieldMonster list) =
        monsters
        |> List.filter (fun fieldMonster ->
            fieldMonster.Modifications
            |> List.exists (fun modification -> modificationSource modification = sourceCardId))

    let private removalEventsForActiveBuffs (state: GameState) (card: Card) (eligible: Eligible) =
        BuffBehaviourCore.removalEventsForSource card.id (
            BuffBehaviourCore.eligibleMonstersOnField state eligible
            |> monstersWithModificationsFrom card.id
        )

    let private fieldMonsterFromEvent (state: GameState) (event: GameEvent) =
        match event with
        | Summoned (monsterId, _) | Set (monsterId, _) | FlipSummoned monsterId | Flipped monsterId ->
            GameQueries.findFieldMonsterByCardId state monsterId
            |> Option.map (fun (_, _, fieldMonster) -> fieldMonster)
        | _ -> None

    let private faceUpEligibleMonsters (state: GameState) (eligible: Eligible) =
        BuffBehaviourCore.eligibleMonstersOnField state (fun fieldMonster ->
            FiltersImpl.faceUp fieldMonster && eligible fieldMonster)

    let private prependResolvedEvents (extraEvents: GameEvent list) (resolution: ActionResolution) =
        match resolution with
        | ActionResolution.Resolved events -> ActionResolution.Resolved (extraEvents @ events)
        | other -> other

    let fieldBuffLayer (eligible: Eligible) (buff: Buff) (card: Card) : Card =
        { card with
            activate =
                fun state ->
                    match card.activate state with
                    | Ok (ActionResolution.Resolved events) ->
                        let monsters = BuffBehaviourCore.eligibleMonstersOnField state eligible
                        let buffEvents =
                            BuffBehaviourCore.modificationEventsForRule card.id eligible buff monsters

                        Ok (ActionResolution.Resolved (events @ buffEvents))
                    | other -> other
            onDestroyed =
                fun state ->
                    let removalEvents = removalEventsForActiveBuffs state card eligible
                    card.onDestroyed state |> prependResolvedEvents removalEvents
            continuousEffect =
                fun state event ->
                    match fieldMonsterFromEvent state event with
                    | Some fieldMonster when eligible fieldMonster ->
                        let buffEvents =
                            BuffBehaviourCore.modificationEventsForRule card.id eligible buff [ fieldMonster ]

                        card.continuousEffect state event |> prependResolvedEvents buffEvents
                    | _ -> card.continuousEffect state event }

    let equipBuffLayer (eligible: Eligible) (buff: Buff) (card: Card) : Card =
        { card with
            canActivate =
                fun state ->
                    card.canActivate state
                    && not (List.isEmpty (faceUpEligibleMonsters state eligible))
            activate =
                fun state ->
                    match card.activate state with
                    | Ok (ActionResolution.AwaitingInput (partialEvents, choices, baseContinueWith)) ->
                        let filteredChoices =
                            choices
                            |> List.filter (function
                                | SelectTarget (Target.Card monsterCardId) ->
                                    match GameQueries.findFieldMonsterByCardId state monsterCardId with
                                    | Some (_, _, fieldMonster) ->
                                        FiltersImpl.faceUp fieldMonster && eligible fieldMonster
                                    | None -> false
                                | _ -> true)

                        let wrappedContinueWith (action: GameAction) =
                            match baseContinueWith action with
                            | Ok (ActionResolution.Resolved events) ->
                                match action with
                                | SelectTarget (Target.Card monsterCardId) ->
                                    match GameQueries.findFieldMonsterByCardId state monsterCardId with
                                    | Some (_, _, fieldMonster) when eligible fieldMonster ->
                                        let buffEvents =
                                            BuffBehaviourCore.modificationEventsForRule
                                                card.id
                                                eligible
                                                buff
                                                [ fieldMonster ]

                                        Ok (ActionResolution.Resolved (events @ buffEvents))
                                    | _ -> baseContinueWith action
                                | _ -> baseContinueWith action
                            | other -> other

                        Ok (ActionResolution.AwaitingInput (partialEvents, filteredChoices, wrappedContinueWith))
                    | other -> other
            onDestroyed =
                fun state ->
                    let removalEvents =
                        BuffBehaviourCore.removalEventsForSource card.id (
                            faceUpEligibleMonsters state eligible
                            |> monstersWithModificationsFrom card.id
                        )

                    card.onDestroyed state |> prependResolvedEvents removalEvents
            continuousEffect =
                fun state event ->
                    match event with
                    | Destroyed monsterCardId ->
                        match GameQueries.equippedTo state card.id with
                        | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                            card.continuousEffect state event
                            |> prependResolvedEvents [ ModificationRemoved (monsterCardId, card.id) ]
                        | _ -> card.continuousEffect state event
                    | _ -> card.continuousEffect state event }
