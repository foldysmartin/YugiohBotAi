namespace YugiohBot.CardEffects

module internal BuffBehaviourCore =

    open YugiohBot.Duel

    let modificationSource = function
        | AttackIncrease (_, source)
        | AttackDecrease (_, source)
        | DefenseIncrease (_, source)
        | DefenseDecrease (_, source)
        | SwapAttackAndDefense source
        | OriginalAttackDefense (_, _, source) -> source

    let buffToModification (sourceCardId: CardId) (buff: Buff) : Modification =
        match buff with
        | IncreaseAttack amount -> AttackIncrease (amount, sourceCardId)
        | IncreaseDefense amount -> DefenseIncrease (amount, sourceCardId)
        | DecreaseAttack amount -> AttackDecrease (amount, sourceCardId)
        | DecreaseDefense amount -> DefenseDecrease (amount, sourceCardId)

    let modificationMatchesBuff (sourceCardId: CardId) (buff: Buff) (modification: Modification) =
        modification = buffToModification sourceCardId buff

    let hasBuffModification (sourceCardId: CardId) (buff: Buff) (fieldMonster: FieldMonster) =
        fieldMonster.Modifications
        |> List.exists (modificationMatchesBuff sourceCardId buff)

    let hasAnyModificationFromSource (sourceCardId: CardId) (fieldMonster: FieldMonster) =
        fieldMonster.Modifications
        |> List.exists (fun modification -> modificationSource modification = sourceCardId)

    let private modificationForBuff (sourceCardId: CardId) (buff: Buff) (monsterCardId: CardId) =
        [ ModificationApplied (monsterCardId, buffToModification sourceCardId buff) ]

    let modificationEventsForRule
        (sourceCardId: CardId)
        (eligible: Eligible)
        (buff: Buff)
        (monsters: FieldMonster list)
        : GameEvent list =
        monsters
        |> List.filter eligible
        |> List.collect (fun fieldMonster ->
            modificationForBuff sourceCardId buff fieldMonster.Card.id)

    let removalEventsForSource (sourceCardId: CardId) (monsters: FieldMonster list) : GameEvent list =
        monsters
        |> List.filter (hasAnyModificationFromSource sourceCardId)
        |> List.map (fun fieldMonster -> ModificationRemoved (fieldMonster.Card.id, sourceCardId))

    let eligibleMonstersOnField (state: GameState) (eligible: Eligible) : FieldMonster list =
        state.Zones
        |> Map.toList
        |> List.collect (fun (_, zones) ->
            zones.MonsterZones |> List.choose id |> List.filter eligible)

    let allMonstersOnField (state: GameState) : FieldMonster list =
        eligibleMonstersOnField state (fun _ -> true)

    let faceUpMonstersOnField (state: GameState) : FieldMonster list =
        state.Zones
        |> Map.toList
        |> List.collect (fun (_, zones) ->
            zones.MonsterZones
            |> List.choose id
            |> List.filter FiltersImpl.faceUp)

    let monstersWithModificationsFrom (sourceCardId: CardId) (monsters: FieldMonster list) : FieldMonster list =
        monsters |> List.filter (hasAnyModificationFromSource sourceCardId)

    let isFaceUpMonsterSourceActive (state: GameState) (sourceCardId: CardId) =
        match GameQueries.findFieldMonsterByCardId state sourceCardId with
        | Some (_, _, { Position = FaceUpAttack | FaceUpDefense }) -> true
        | _ -> false

    let isFaceUpFieldSpellSourceActive (state: GameState) (sourceCardId: CardId) =
        match GameQueries.findCardLocation state sourceCardId with
        | OnField (player, FieldSpellZone) ->
            match state.Zones.[player].FieldZone with
            | Some { Position = FaceUp } -> true
            | _ -> false
        | _ -> false

    let isActiveEquipSource (state: GameState) (sourceCardId: CardId) =
        state.Zones
        |> Map.toList
        |> List.exists (fun (_, zones) ->
            zones.SpellTrapZones
            |> List.choose id
            |> List.exists (fun spellTrap ->
                spellTrap.Card.id = sourceCardId
                && spellTrap.Position = FaceUp
                && spellTrap.EquippedTo.IsSome))

    let reconcileBuffForTargets
        (sourceCardId: CardId)
        (buff: Buff)
        (isActive: GameState -> bool)
        (targetsWhenActive: GameState -> FieldMonster list)
        (state: GameState)
        : GameEvent list =
        let allMonsters = allMonstersOnField state
        let active = isActive state

        let desiredTargets =
            if active then targetsWhenActive state else []

        let desiredIds =
            desiredTargets |> List.map (fun fieldMonster -> fieldMonster.Card.id) |> Set.ofList

        let applyEvents =
            desiredTargets
            |> List.choose (fun fieldMonster ->
                if hasBuffModification sourceCardId buff fieldMonster then
                    None
                else
                    Some (ModificationApplied (fieldMonster.Card.id, buffToModification sourceCardId buff)))

        let removeEvents =
            if not active then
                removalEventsForSource sourceCardId allMonsters
            else
                allMonsters
                |> List.choose (fun fieldMonster ->
                    if
                        not (Set.contains fieldMonster.Card.id desiredIds)
                        && hasBuffModification sourceCardId buff fieldMonster
                    then
                        Some (ModificationRemoved (fieldMonster.Card.id, sourceCardId))
                    else
                        None)

        removeEvents @ applyEvents
        |> List.tryHead
        |> Option.toList

    let appendContinuousReconcile
        (reconcile: GameState -> GameEvent list)
        (innerContinuous: GameState -> ActionResolution)
        (state: GameState)
        : ActionResolution =
        match innerContinuous state with
        | ActionResolution.Resolved innerEvents when not (List.isEmpty innerEvents) ->
            ActionResolution.Resolved [ List.head innerEvents ]
        | ActionResolution.Resolved [] ->
            ActionResolution.Resolved (reconcile state |> List.tryHead |> Option.toList)
        | other -> other
