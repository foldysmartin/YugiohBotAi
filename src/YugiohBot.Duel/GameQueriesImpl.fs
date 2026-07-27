namespace YugiohBot.Duel

module internal GameQueriesImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let opponent = function
        | Player1 -> Player2
        | Player2 -> Player1

    let answeringPlayer (state: DuelState) = state.AnsweringPlayer

    let playerTurn (state: DuelState) = state.Board.PlayerTurn

    let answeringPlayerZones (state: DuelState) = state.Zones.[state.AnsweringPlayer]

    let playerTurnZones (state: DuelState) = state.Zones.[state.Board.PlayerTurn]

    let private findInPlayerZones (player: PlayerId) (zones: PlayerZones) (cardId: CardId) : CardLocation =
        if zones.Hand |> List.exists (fun card -> card.id = cardId) then
            InHand player
        else
            let monsterZone =
                zones.MonsterZones
                |> List.mapi (fun index monster ->
                    monster |> Option.bind (fun fieldMonster ->
                        if fieldMonster.Card.id = cardId then Some index else None))
                |> List.tryPick id

            match monsterZone with
            | Some zoneIndex -> OnField (player, FieldZone.MonsterZone zoneIndex)
            | None ->
                let spellTrapZone =
                    zones.SpellTrapZones
                    |> List.mapi (fun index spellTrap ->
                        spellTrap
                        |> Option.bind (fun fieldSpellTrap ->
                            if fieldSpellTrap.Card.id = cardId then Some index else None))
                    |> List.tryPick id

                match spellTrapZone with
                | Some zoneIndex -> OnField (player, FieldZone.SpellTrapZone zoneIndex)
                | None ->
                    match zones.FieldZone with
                    | Some fieldSpell when fieldSpell.Card.id = cardId -> OnField (player, FieldSpellZone)
                    | _ ->
                        if zones.Graveyard |> List.exists (fun card -> card.id = cardId) then
                            InGraveyard player
                        elif zones.Deck |> List.exists (fun card -> card.id = cardId) then
                            InDeck player
                        else
                            NotFound

    let findCardLocation (state: DuelState) (cardId: CardId) : CardLocation =
        state.Zones
        |> Map.toList
        |> List.tryPick (fun (player, zones) ->
            match findInPlayerZones player zones cardId with
            | NotFound -> None
            | location -> Some location)
        |> Option.defaultValue NotFound

    let findCardLocationFromGameState (state: GameState) (cardId: CardId) : CardLocation =
        state.Zones
        |> Map.toList
        |> List.tryPick (fun (player, zones) ->
            match findInPlayerZones player zones cardId with
            | NotFound -> None
            | location -> Some location)
        |> Option.defaultValue NotFound

    let emptyMonsterZoneIndices (zones: PlayerZones) =
        zones.MonsterZones
        |> List.mapi (fun index zone -> if zone.IsNone then Some index else None)
        |> List.choose id

    let emptySpellTrapZoneIndices (zones: PlayerZones) =
        zones.SpellTrapZones
        |> List.mapi (fun index zone -> if zone.IsNone then Some index else None)
        |> List.choose id

    let monstersInZone (zones: PlayerZones) =
        zones.MonsterZones
        |> List.mapi (fun index monster -> monster |> Option.map (fun fieldMonster -> index, fieldMonster))
        |> List.choose id

    let monsterStats (monster: FieldMonster) =
        match monster.Card.info with
        | CardInfo.Monster (_, printedAtk, printedDef, _, _, _) ->
            let originalBase =
                monster.Modifications
                |> List.tryFindBack (function OriginalAttackDefense _ -> true | _ -> false)
                |> Option.map (function
                    | OriginalAttackDefense (attack, defense, _) -> attack, defense
                    | _ -> printedAtk, printedDef)

            let baseAtk, baseDef =
                match originalBase with
                | Some (attack, defense) -> attack, defense
                | None -> printedAtk, printedDef

            let swapCount =
                monster.Modifications
                |> List.filter (function SwapAttackAndDefense _ -> true | _ -> false)
                |> List.length

            let swappedAtk, swappedDef =
                if swapCount % 2 = 1 then (baseDef, baseAtk)
                else (baseAtk, baseDef)

            let atkBonus =
                monster.Modifications
                |> List.sumBy (function
                    | AttackIncrease (amount, _) -> amount
                    | AttackDecrease (amount, _) -> -amount
                    | _ -> 0)

            let defBonus =
                monster.Modifications
                |> List.sumBy (function
                    | DefenseIncrease (amount, _) -> amount
                    | DefenseDecrease (amount, _) -> -amount
                    | _ -> 0)

            max 0 (swappedAtk + atkBonus), max 0 (swappedDef + defBonus)
        | _ -> 0, 0

    let canNormalSummonOrSet (state: DuelState) =
        match state.Zones |> Map.tryFind state.AnsweringPlayer with
        | None -> false
        | Some zones -> zones.NormalSummonOnTurn <> Some state.Board.TurnNumber

    let canNormalSummonOrSetFromGameState (state: GameState) =
        match state.Zones |> Map.tryFind state.AnsweringPlayer with
        | None -> false
        | Some zones -> zones.NormalSummonOnTurn <> Some state.TurnNumber

    let isMainPhase (state: DuelState) =
        state.Board.Phase = MainPhase1 || state.Board.Phase = MainPhase2

    let isMainPhaseFromGameState (state: GameState) =
        state.Phase = MainPhase1 || state.Phase = MainPhase2

    let isBattlePhaseIdle (state: DuelState) =
        state.Board.Phase = BattlePhase BattleStep.Battle

    let isBattlePhaseIdleFromGameState (state: GameState) =
        state.Phase = BattlePhase BattleStep.Battle

    let spellTrapZoneCount = 5

    let isSpellTrapZoneEmpty (zones: PlayerZones) (zoneIndex: int) =
        zones.SpellTrapZones.[zoneIndex].IsNone

    let allSpellTrapZonesEmpty (zones: PlayerZones) =
        zones.SpellTrapZones |> List.forall Option.isNone

    let isFieldZoneEmpty (zones: PlayerZones) =
        zones.FieldZone.IsNone

    let findFieldMonsterByCardId (state: DuelState) (cardId: CardId) : (PlayerId * int * FieldMonster) option =
        state.Zones
        |> Map.toList
        |> List.tryPick (fun (player, zones) ->
            zones.MonsterZones
            |> List.mapi (fun index monster ->
                monster
                |> Option.bind (fun fieldMonster ->
                    if fieldMonster.Card.id = cardId then Some (player, index, fieldMonster) else None))
            |> List.tryPick id)

    let findFieldMonsterByCardIdFromGameState (state: GameState) (cardId: CardId) : (PlayerId * int * FieldMonster) option =
        state.Zones
        |> Map.toList
        |> List.tryPick (fun (player, zones) ->
            zones.MonsterZones
            |> List.mapi (fun index monster ->
                monster
                |> Option.bind (fun fieldMonster ->
                    if fieldMonster.Card.id = cardId then Some (player, index, fieldMonster) else None))
            |> List.tryPick id)

    let private equippedToInZones (zonesMap: Map<PlayerId, PlayerZones>) (equipCardId: CardId) : CardId option =
        let fromSpellTrapZones =
            zonesMap
            |> Map.toList
            |> List.tryPick (fun (_, zones) ->
                zones.SpellTrapZones
                |> List.choose id
                |> List.tryFind (fun spellTrap ->
                    spellTrap.Card.id = equipCardId && spellTrap.EquippedTo.IsSome)
                |> Option.bind (fun spellTrap -> spellTrap.EquippedTo))

        match fromSpellTrapZones with
        | Some monsterCardId -> Some monsterCardId
        | None ->
            zonesMap
            |> Map.toList
            |> List.tryPick (fun (_, zones) ->
                match zones.FieldZone with
                | Some fieldSpell when fieldSpell.Card.id = equipCardId && fieldSpell.EquippedTo.IsSome ->
                    fieldSpell.EquippedTo
                | _ -> None)

    let equippedTo (state: DuelState) (equipCardId: CardId) : CardId option =
        equippedToInZones state.Zones equipCardId

    let equippedToFromGameState (state: GameState) (equipCardId: CardId) : CardId option =
        equippedToInZones state.Zones equipCardId

    let private equipsOnMonsterInZones (zonesMap: Map<PlayerId, PlayerZones>) (monsterCardId: CardId) : CardId list =
        let fromSpellTrapZones =
            zonesMap
            |> Map.toList
            |> List.collect (fun (_, zones) ->
                zones.SpellTrapZones
                |> List.choose (fun spellTrap ->
                    spellTrap
                    |> Option.bind (fun fieldSpellTrap ->
                        match fieldSpellTrap.EquippedTo with
                        | Some equippedMonsterId when equippedMonsterId = monsterCardId ->
                            Some fieldSpellTrap.Card.id
                        | _ -> None)))

        let fromFieldZone =
            zonesMap
            |> Map.toList
            |> List.choose (fun (_, zones) ->
                match zones.FieldZone with
                | Some fieldSpell when fieldSpell.EquippedTo = Some monsterCardId ->
                    Some fieldSpell.Card.id
                | _ -> None)

        fromSpellTrapZones @ fromFieldZone

    let equipsOnMonster (state: DuelState) (monsterCardId: CardId) : CardId list =
        equipsOnMonsterInZones state.Zones monsterCardId

    let equipsOnMonsterFromGameState (state: GameState) (monsterCardId: CardId) : CardId list =
        equipsOnMonsterInZones state.Zones monsterCardId

    let answeringPlayerZonesFromGameState (state: GameState) = state.Zones.[state.AnsweringPlayer]

    let playerTurnFromGameState (state: GameState) = state.PlayerTurn

    let playerTurnZonesFromGameState (state: GameState) = state.Zones.[state.PlayerTurn]
