namespace YugiohBot.CardEffects

module internal BuffBehaviourCore =

    open YugiohBot.Board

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

    let hasBuffModification (sourceCardId: CardId) (buff: Buff) (fieldMonster: Board.FieldMonster) =
        fieldMonster.Modifications
        |> List.exists (modificationMatchesBuff sourceCardId buff)

    let hasAnyModificationFromSource (sourceCardId: CardId) (fieldMonster: Board.FieldMonster) =
        fieldMonster.Modifications
        |> List.exists (fun modification -> modificationSource modification = sourceCardId)

    let private modificationForBuff (sourceCardId: CardId) (buff: Buff) (monsterCardId: CardId) =
        [ ModificationApplied (monsterCardId, buffToModification sourceCardId buff) ]

    let modificationEventsForRule
        (sourceCardId: CardId)
        (filter: Filter)
        (buff: Buff)
        (state: Board.BoardState)
        : Event list =
        filter state
        |> List.collect (fun fieldMonster ->
            modificationForBuff sourceCardId buff fieldMonster.Card.id)

    let removalEventsForSource (sourceCardId: CardId) (monsters: Board.FieldMonster list) : Event list =
        monsters
        |> List.filter (hasAnyModificationFromSource sourceCardId)
        |> List.map (fun fieldMonster -> ModificationRemoved (fieldMonster.Card.id, sourceCardId))

    let allMonstersOnField (state: Board.BoardState) : Board.FieldMonster list =
        FiltersImpl.allFieldMonsters state

    let faceUpMonstersOnField (state: Board.BoardState) : Board.FieldMonster list =
        FiltersImpl.faceUp state

    let monstersWithModificationsFrom (sourceCardId: CardId) (monsters: Board.FieldMonster list) : Board.FieldMonster list =
        monsters |> List.filter (hasAnyModificationFromSource sourceCardId)

    let isFaceUpMonsterSourceActive (state: Board.BoardState) (sourceCardId: CardId) =
        match BoardQueries.findFieldMonsterByCardId state sourceCardId with
        | Some (_, _, { Position = FaceUpAttack | FaceUpDefense }) -> true
        | _ -> false

    let isFaceUpFieldSpellSourceActive (state: Board.BoardState) (sourceCardId: CardId) =
        match BoardQueries.findCardLocation state sourceCardId with
        | Some (BoardQueries.OnField (player, FieldSpellZone)) ->
            match (PlayerPair.get player state.Zones).FieldZone with
            | Some { Position = FaceUp } -> true
            | _ -> false
        | _ -> false

    let isActiveEquipSource (state: Board.BoardState) (sourceCardId: CardId) =
        state.Zones
        |> PlayerPair.toList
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
        (isActive: Board.BoardState -> bool)
        (targetsWhenActive: Board.BoardState -> Board.FieldMonster list)
        (state: Board.BoardState)
        : Event list =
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
        (reconcile: Board.BoardState -> Event list)
        (innerContinuous: Board.BoardState -> ActionResolution)
        (state: Board.BoardState)
        : ActionResolution =
        match innerContinuous state with
        | ActionResolution.Resolvable resolve ->
            match resolve state with
            | head :: _ -> ActionResolution.Resolvable (fun _ -> [ head ])
            | [] ->
                ActionResolution.Resolvable (fun s -> reconcile s |> List.tryHead |> Option.toList)
        | other -> other
