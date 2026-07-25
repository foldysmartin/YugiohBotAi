namespace YugiohBot.CardEffects

open YugiohBot.Duel

module internal FiltersImpl =

    let private opponentOf =
        function
        | Player1 -> Player2
        | Player2 -> Player1

    let allFieldMonsters (state: GameState) : FieldMonster list =
        state.Zones
        |> Map.toList
        |> List.collect (fun (_, zones) -> zones.MonsterZones |> List.choose id)

    let allFieldSpellTrapsWithController (state: GameState) : (PlayerId * FieldSpellTrap) list =
        state.Zones
        |> Map.toList
        |> List.collect (fun (player, zones) ->
            let fromSpellTrapZones =
                zones.SpellTrapZones
                |> List.choose id
                |> List.map (fun spellTrap -> player, spellTrap)

            let fromFieldZone =
                match zones.FieldZone with
                | Some fieldSpell -> [ player, fieldSpell ]
                | None -> []

            fromSpellTrapZones @ fromFieldZone)

    let isFaceUp (fieldMonster: FieldMonster) =
        match fieldMonster.Position with
        | FaceUpAttack | FaceUpDefense -> true
        | FaceDownDefense -> false

    let private cardName (card: Card) =
        match card.info with
        | CardInfo.Monster (name, _, _, _, _, _) -> name
        | CardInfo.Spell (name, _) -> name
        | CardInfo.Trap (name, _) -> name

    let private byCardId (monsters: FieldMonster list) =
        monsters |> List.map (fun fieldMonster -> fieldMonster.Card.id) |> Set.ofList

    let private bySpellTrapCardId (spellTraps: FieldSpellTrap list) =
        spellTraps |> List.map (fun spellTrap -> spellTrap.Card.id) |> Set.ofList

    let hasType (monsterType: MonsterType) : Filter =
        fun state ->
            allFieldMonsters state
            |> List.filter (fun fieldMonster ->
                match fieldMonster.Card.info with
                | CardInfo.Monster (_, _, _, _, cardMonsterType, _) -> cardMonsterType = monsterType
                | _ -> false)

    let hasAttribute (attribute: Attribute) : Filter =
        fun state ->
            allFieldMonsters state
            |> List.filter (fun fieldMonster ->
                match fieldMonster.Card.info with
                | CardInfo.Monster (_, _, _, _, _, cardAttribute) -> cardAttribute = attribute
                | _ -> false)

    let faceUp : Filter =
        fun state -> allFieldMonsters state |> List.filter isFaceUp

    let hasName (name: string) : Filter =
        fun state ->
            allFieldMonsters state
            |> List.filter (fun fieldMonster -> cardName fieldMonster.Card = name)

    let controlledByActivePlayer : Filter =
        fun state ->
            match state.Zones |> Map.tryFind state.ActivePlayer with
            | Some zones -> zones.MonsterZones |> List.choose id
            | None -> []

    let opponentMonster : FieldTargetFilter =
        fun state _source ->
            match state.Zones |> Map.tryFind (opponentOf state.ActivePlayer) with
            | Some zones ->
                zones.MonsterZones
                |> List.choose id
                |> List.map (fun fieldMonster -> fieldMonster.Card.id)
            | None -> []

    let allOf (filters: Filter list) : Filter =
        fun state ->
            match filters with
            | [] -> allFieldMonsters state
            | first :: rest ->
                let intersection =
                    rest
                    |> List.fold
                        (fun acc filter -> Set.intersect acc (byCardId (filter state)))
                        (byCardId (first state))

                first state
                |> List.filter (fun fieldMonster -> Set.contains fieldMonster.Card.id intersection)

    let anyOf (filters: Filter list) : Filter =
        fun state ->
            let unionIds =
                filters
                |> List.fold (fun acc filter -> Set.union acc (byCardId (filter state))) Set.empty

            allFieldMonsters state
            |> List.filter (fun fieldMonster -> Set.contains fieldMonster.Card.id unionIds)

    let equipHasName (name: string) : EquipFilter =
        fun state ->
            allFieldSpellTrapsWithController state
            |> List.map snd
            |> List.filter (fun spellTrap -> cardName spellTrap.Card = name)

    // Rule B: count turns strictly after ActivatedOnTurn whose turn player was the equip controller.
    let private ownerOfTurn (state: GameState) (turn: int) : PlayerId =
        if (state.TurnNumber - turn) % 2 = 0 then
            state.PlayerTurn
        else
            opponentOf state.PlayerTurn

    let private yourTurnCountSinceActivation
        (state: GameState)
        (controller: PlayerId)
        (activatedOn: int)
        : int =
        if state.TurnNumber <= activatedOn then
            0
        else
            [ activatedOn + 1 .. state.TurnNumber ]
            |> List.filter (fun turn -> ownerOfTurn state turn = controller)
            |> List.length

    let turnsSinceActivatedAtLeast (minimum: int) : EquipFilter =
        fun state ->
            allFieldSpellTrapsWithController state
            |> List.choose (fun (controller, spellTrap) ->
                match spellTrap.ActivatedOnTurn with
                | None -> None
                | Some activatedOn ->
                    let count = yourTurnCountSinceActivation state controller activatedOn

                    if count >= minimum then
                        Some spellTrap
                    else
                        None)

    let equipAllOf (filters: EquipFilter list) : EquipFilter =
        fun state ->
            match filters with
            | [] -> allFieldSpellTrapsWithController state |> List.map snd
            | first :: rest ->
                let intersection =
                    rest
                    |> List.fold
                        (fun acc filter -> Set.intersect acc (bySpellTrapCardId (filter state)))
                        (bySpellTrapCardId (first state))

                first state
                |> List.filter (fun spellTrap -> Set.contains spellTrap.Card.id intersection)

    let equipAnyOf (filters: EquipFilter list) : EquipFilter =
        fun state ->
            let unionIds =
                filters
                |> List.fold (fun acc filter -> Set.union acc (bySpellTrapCardId (filter state))) Set.empty

            allFieldSpellTrapsWithController state
            |> List.map snd
            |> List.filter (fun spellTrap -> Set.contains spellTrap.Card.id unionIds)

    let hasEquip (equipFilter: EquipFilter) : Filter =
        fun state ->
            let equippedMonsterIds =
                equipFilter state
                |> List.choose (fun spellTrap -> spellTrap.EquippedTo)
                |> Set.ofList

            allFieldMonsters state
            |> List.filter (fun fieldMonster -> Set.contains fieldMonster.Card.id equippedMonsterIds)
