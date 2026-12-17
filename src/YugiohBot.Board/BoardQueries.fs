namespace YugiohBot.Board

open YugiohBot.Board.Board

module BoardQueries =
    type BoardCardLocation =
        | InHand of player: PlayerId
        | OnField of player: PlayerId * zone: FieldZone
        | InGraveyard of player: PlayerId
        | InDeck of player: PlayerId

    let playerTurn (state: BoardState) = state.PlayerTurn

    let answeringPlayerZones (answeringPlayer: PlayerId) (state: BoardState) =
        PlayerPair.get answeringPlayer state.Zones

    let playerTurnZones (state: BoardState) = PlayerPair.get state.PlayerTurn state.Zones

    let private findInPlayerZones (player: PlayerId) (zones: PlayerZones) (cardId: CardId) : BoardCardLocation option =
        if zones.Hand |> List.exists (fun card -> card.id = cardId) then
            Some (InHand player)
        else
            let monsterZone =
                zones.MonsterZones
                |> List.mapi (fun index monster ->
                    monster |> Option.bind (fun fieldMonster -> if fieldMonster.Card.id = cardId then Some index else None))
                |> List.tryPick id

            match monsterZone with
            | Some zoneIndex -> Some (OnField (player, FieldZone.MonsterZone zoneIndex))
            | None ->
                let spellTrapZone =
                    zones.SpellTrapZones
                    |> List.mapi (fun index spellTrap ->
                        spellTrap
                        |> Option.bind (fun fieldSpellTrap ->
                            if fieldSpellTrap.Card.id = cardId then Some index else None))
                    |> List.tryPick id

                match spellTrapZone with
                | Some zoneIndex -> Some (OnField (player, FieldZone.SpellTrapZone zoneIndex))
                | None ->
                    match zones.FieldZone with
                    | Some fieldSpell when fieldSpell.Card.id = cardId -> Some (OnField (player, FieldSpellZone))
                    | _ ->
                        if zones.Graveyard |> List.exists (fun card -> card.id = cardId) then
                            Some (InGraveyard player)
                        elif zones.Deck |> List.exists (fun card -> card.id = cardId) then
                            Some (InDeck player)
                        else
                            None

    let findCardLocation (state: BoardState) (cardId: CardId) : BoardCardLocation option =
        PlayerPair.toList state.Zones
        |> List.tryPick (fun (player, zones) -> findInPlayerZones player zones cardId)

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

    let canNormalSummonOrSet (answeringPlayer: PlayerId) (state: BoardState) =
        let zones = PlayerPair.get answeringPlayer state.Zones
        zones.NormalSummonOnTurn <> Some state.TurnNumber

    let isMainPhase (state: BoardState) =
        state.Phase = MainPhase1 || state.Phase = MainPhase2

    let isBattlePhaseIdle (state: BoardState) =
        state.Phase = BattlePhase BattleStep.Battle

    let spellTrapZoneCount = 5

    let isSpellTrapZoneEmpty (zones: PlayerZones) (zoneIndex: int) =
        zones.SpellTrapZones.[zoneIndex].IsNone

    let allSpellTrapZonesEmpty (zones: PlayerZones) =
        zones.SpellTrapZones |> List.forall Option.isNone

    let isFieldZoneEmpty (zones: PlayerZones) =
        zones.FieldZone.IsNone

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

    let findFieldMonsterByCardId (state: BoardState) (cardId: CardId) : (PlayerId * int * FieldMonster) option =
        PlayerPair.toList state.Zones
        |> List.tryPick (fun (player, zones) ->
            zones.MonsterZones
            |> List.mapi (fun index monster ->
                monster
                |> Option.bind (fun fieldMonster ->
                    if fieldMonster.Card.id = cardId then Some (player, index, fieldMonster) else None))
            |> List.tryPick id)

    let private equippedToInZones (zonesMap: PlayerPair<PlayerZones>) (equipCardId: CardId) : CardId option =
        let fromSpellTrapZones =
            zonesMap
            |> PlayerPair.toList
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
            |> PlayerPair.toList
            |> List.tryPick (fun (_, zones) ->
                match zones.FieldZone with
                | Some fieldSpell when fieldSpell.Card.id = equipCardId && fieldSpell.EquippedTo.IsSome ->
                    fieldSpell.EquippedTo
                | _ -> None)

    let equippedTo (state: BoardState) (equipCardId: CardId) : CardId option =
        equippedToInZones state.Zones equipCardId

    let private equipsOnMonsterInZones (zonesMap: PlayerPair<PlayerZones>) (monsterCardId: CardId) : CardId list =
        let fromSpellTrapZones =
            zonesMap
            |> PlayerPair.toList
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
            |> PlayerPair.toList
            |> List.choose (fun (_, zones) ->
                match zones.FieldZone with
                | Some fieldSpell when fieldSpell.EquippedTo = Some monsterCardId ->
                    Some fieldSpell.Card.id
                | _ -> None)

        fromSpellTrapZones @ fromFieldZone

    let equipsOnMonster (state: BoardState) (monsterCardId: CardId) : CardId list =
        equipsOnMonsterInZones state.Zones monsterCardId
