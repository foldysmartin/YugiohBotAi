namespace YugiohBot.CardEffects

open YugiohBot.Board
open YugiohBot.ValueObjects

open YugiohBot.Duel
module internal FiltersImpl =

    let private opponentOf =
        function
        | Player1 -> Player2
        | Player2 -> Player1

    let allFieldMonsters (state: Board.BoardState) : Board.FieldMonster list =
        state.Zones
        |> PlayerPair.toList
        |> List.collect (fun (_, zones) -> zones.MonsterZones |> ZoneRow.choose Some)

    let allFieldSpellTrapsWithController (state: Board.BoardState) : (PlayerId * Board.FieldSpellTrap) list =
        state.Zones
        |> PlayerPair.toList
        |> List.collect (fun (player, zones) ->
            let fromSpellTrapZones =
                zones.SpellTrapZones
                |> ZoneRow.choose (fun spellTrap -> Some (player, spellTrap))

            let fromFieldZone =
                match zones.FieldZone with
                | Some fieldSpell -> [ player, fieldSpell ]
                | None -> []

            fromSpellTrapZones @ fromFieldZone)

    let private markedForBattleDestruction (state: Board.BoardState) : Set<CardId> =
        match state.Phase with
        | BattlePhase (BattleStep.Damage (_, (DamageTiming.AfterDamageCalculation (_, destroyed) | DamageTiming.End destroyed))) ->
            Set.ofArray destroyed
        | _ -> Set.empty

    /// Field monsters an effect may select, with their controller: every monster on the field except
    /// those the current Damage Step has marked for destruction by battle. Every monster-selecting
    /// <see cref="T:YugiohBot.CardEffects.FieldTargetFilter"/> draws from here.
    let private targetableFieldMonsters (state: Board.BoardState) : (PlayerId * Board.FieldMonster) list =
        let marked = markedForBattleDestruction state

        state.Zones
        |> PlayerPair.toList
        |> List.collect (fun (player, zones) ->
            zones.MonsterZones |> ZoneRow.choose (fun fieldMonster -> Some (player, fieldMonster)))
        |> List.filter (fun (_, fieldMonster) -> not (Set.contains fieldMonster.Card.id marked))

    let private targetableMonsterIdsWhere
        (keep: PlayerId -> Board.FieldMonster -> bool)
        (state: Board.BoardState)
        : CardId list =
        targetableFieldMonsters state
        |> List.filter (fun (controller, fieldMonster) -> keep controller fieldMonster)
        |> List.map (fun (_, fieldMonster) -> fieldMonster.Card.id)

    let private targetableMonsterIds (state: Board.BoardState) : CardId list =
        targetableMonsterIdsWhere (fun _ _ -> true) state

    let private targetableMonsterIdsControlledBy (player: PlayerId) (state: Board.BoardState) : CardId list =
        targetableMonsterIdsWhere (fun controller _ -> controller = player) state

    let isFaceUp (fieldMonster: Board.FieldMonster) =
        match fieldMonster.Position with
        | FaceUpAttack | FaceUpDefense -> true
        | FaceDownDefense -> false

    let private cardName (card: CardData) =
        match card.info with
        | CardInfo.Monster (name, _, _, _, _, _) -> name
        | CardInfo.Spell (name, _) -> name
        | CardInfo.Trap (name, _) -> name

    let private byCardId (monsters: Board.FieldMonster list) =
        monsters |> List.map (fun fieldMonster -> fieldMonster.Card.id) |> Set.ofList

    let private bySpellTrapCardId (spellTraps: Board.FieldSpellTrap list) =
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
            PlayerPair.get state.PlayerTurn state.Zones
            |> fun zones -> zones.MonsterZones
            |> ZoneRow.choose Some

    let private fieldControlledByActivePlayer : FieldTargetFilter =
        fun state _source -> targetableMonsterIdsControlledBy state.PlayerTurn state

    let opponentMonster : FieldTargetFilter =
        fun state _source -> targetableMonsterIdsControlledBy (opponentOf state.PlayerTurn) state

    let monster : FieldTargetFilter =
        fun state _source -> targetableMonsterIds state

    let self : FieldTargetFilter =
        fun state source ->
            let onField =
                targetableMonsterIds state |> List.contains source
                || allFieldSpellTrapsWithController state
                   |> List.exists (fun (_, spellTrap) -> spellTrap.Card.id = source)

            if onField then [ source ] else []

    let private allSpellTrapZoneOccupants (state: Board.BoardState) : Board.FieldSpellTrap list =
        state.Zones
        |> PlayerPair.toList
        |> List.collect (fun (_, zones) -> zones.SpellTrapZones |> ZoneRow.choose Some)

    let private fieldTargetIds (spellTraps: Board.FieldSpellTrap list) =
        spellTraps |> List.map (fun spellTrap -> spellTrap.Card.id)

    let private isSpellTrapFaceUp (spellTrap: Board.FieldSpellTrap) =
        match spellTrap.Position with
        | FaceUp -> true
        | FaceDown -> false

    let private isSpellTrapFaceDown (spellTrap: Board.FieldSpellTrap) =
        match spellTrap.Position with
        | FaceDown -> true
        | FaceUp -> false

    let private isTrapCard (card: CardData) =
        match card.info with
        | CardInfo.Trap _ -> true
        | _ -> false

    let private fieldFaceUp : FieldTargetFilter =
        fun state _source ->
            let monsterIds = targetableMonsterIdsWhere (fun _ fieldMonster -> isFaceUp fieldMonster) state

            let spellTrapIds =
                allFieldSpellTrapsWithController state
                |> List.map snd
                |> List.filter isSpellTrapFaceUp
                |> fieldTargetIds

            monsterIds @ spellTrapIds

    let private fieldFaceDown : FieldTargetFilter =
        fun state _source ->
            let monsterIds = targetableMonsterIdsWhere (fun _ fieldMonster -> not (isFaceUp fieldMonster)) state

            let spellTrapIds =
                allFieldSpellTrapsWithController state
                |> List.map snd
                |> List.filter isSpellTrapFaceDown
                |> fieldTargetIds

            monsterIds @ spellTrapIds

    // A trap only ever sits in a spell/trap zone, so the monster zones are not searched.
    let private isTrap : FieldTargetFilter =
        fun state _source ->
            allFieldSpellTrapsWithController state
            |> List.map snd
            |> List.filter (fun spellTrap -> isTrapCard spellTrap.Card)
            |> fieldTargetIds

    let private inSpellTrapZone : FieldTargetFilter =
        fun state _source ->
            allSpellTrapZoneOccupants state |> fieldTargetIds

    let private fieldAllOf (filters: FieldTargetFilter list) : FieldTargetFilter =
        fun state source ->
            match filters with
            | [] ->
                let monsterIds = targetableMonsterIds state

                let spellTrapIds =
                    allFieldSpellTrapsWithController state
                    |> List.map (fun (_, spellTrap) -> spellTrap.Card.id)

                monsterIds @ spellTrapIds
            | first :: rest ->
                let intersection =
                    rest
                    |> List.fold
                        (fun acc filter -> Set.intersect acc (Set.ofList (filter state source)))
                        (Set.ofList (first state source))

                first state source
                |> List.filter (fun cardId -> Set.contains cardId intersection)

    let private fieldAnyOf (filters: FieldTargetFilter list) : FieldTargetFilter =
        fun state source ->
            filters
            |> List.collect (fun filter -> filter state source)
            |> List.distinct

    module Field =
        let faceUp = fieldFaceUp
        let faceDown = fieldFaceDown
        let isTrap = isTrap
        let inSpellTrapZone = inSpellTrapZone
        let controlledByActivePlayer = fieldControlledByActivePlayer
        let allOf = fieldAllOf
        let anyOf = fieldAnyOf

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
    let private ownerOfTurn (state: Board.BoardState) (turn: int) : PlayerId =
        if (Positive.value state.TurnNumber - turn) % 2 = 0 then
            state.PlayerTurn
        else
            opponentOf state.PlayerTurn

    let private yourTurnCountSinceActivation
        (state: Board.BoardState)
        (controller: PlayerId)
        (activatedOn: int)
        : int =
        [ activatedOn + 1 .. Positive.value state.TurnNumber ]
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

    let hasNoEquip (equipFilter: EquipFilter) : Filter =
        fun state ->
            let monstersWithEquip = byCardId (hasEquip equipFilter state)

            allFieldMonsters state
            |> List.filter (fun fieldMonster -> not (Set.contains fieldMonster.Card.id monstersWithEquip))
