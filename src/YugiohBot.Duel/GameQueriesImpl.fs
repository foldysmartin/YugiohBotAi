namespace YugiohBot.Duel

module internal GameQueriesImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let opponent = function
        | Player1 -> Player2
        | Player2 -> Player1

    let answeringPlayer (state: DuelState) = state.AnsweringPlayer

    let private toBoardCardLocation =
        function
        | BoardQueries.InHand player -> InHand player
        | BoardQueries.OnField (player, zone) -> OnField (player, zone)
        | BoardQueries.InGraveyard player -> InGraveyard player
        | BoardQueries.InDeck player -> InDeck player

    let private boardFromGameState (state: GameState) =
        CardDataProjection.ofGameStateBoardFields state

    let private findInPlayerZones (player: PlayerId) (zones: PlayerZones) (cardId: CardId) : CardLocation option =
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

    let private findCardLocationInZones (zonesMap: Map<PlayerId, PlayerZones>) (cardId: CardId) =
        zonesMap
        |> Map.toList
        |> List.tryPick (fun (player, zones) -> findInPlayerZones player zones cardId)
        |> Option.defaultValue NotFound

    let private equippedToInDuelZones (zonesMap: Map<PlayerId, PlayerZones>) (equipCardId: CardId) : CardId option =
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

    let private equipsOnMonsterInDuelZones (zonesMap: Map<PlayerId, PlayerZones>) (monsterCardId: CardId) : CardId list =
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

    let playerTurn (state: DuelState) = BoardQueries.playerTurn state.Board

    let answeringPlayerZones (state: DuelState) = state.Zones.[state.AnsweringPlayer]

    let playerTurnZones (state: DuelState) = state.Zones.[BoardQueries.playerTurn state.Board]

    let findCardLocation (state: DuelState) (cardId: CardId) : CardLocation =
        BoardQueries.findCardLocation state.Board cardId
        |> Option.map toBoardCardLocation
        |> Option.defaultWith (fun () -> findCardLocationInZones state.Zones cardId)

    let findCardLocationFromGameState (state: GameState) (cardId: CardId) : CardLocation =
        BoardQueries.findCardLocation (boardFromGameState state) cardId
        |> Option.map toBoardCardLocation
        |> Option.defaultValue NotFound

    let emptyMonsterZoneIndices (zones: PlayerZones) =
        zones
        |> CardDataProjection.ofPlayerZones
        |> BoardQueries.emptyMonsterZoneIndices

    let emptySpellTrapZoneIndices (zones: PlayerZones) =
        zones
        |> CardDataProjection.ofPlayerZones
        |> BoardQueries.emptySpellTrapZoneIndices

    let monstersInZone (zones: PlayerZones) =
        zones.MonsterZones
        |> List.mapi (fun index monster -> monster |> Option.map (fun fieldMonster -> index, fieldMonster))
        |> List.choose id

    let monsterStats (monster: FieldMonster) =
        monster
        |> CardDataProjection.ofFieldMonster
        |> BoardQueries.monsterStats

    let canNormalSummonOrSet (state: DuelState) =
        BoardQueries.canNormalSummonOrSet state.AnsweringPlayer state.Board

    let canNormalSummonOrSetFromGameState (state: GameState) =
        BoardQueries.canNormalSummonOrSet state.AnsweringPlayer (boardFromGameState state)

    let isMainPhase (state: DuelState) =
        BoardQueries.isMainPhase state.Board

    let isMainPhaseFromGameState (state: GameState) =
        BoardQueries.isMainPhase (boardFromGameState state)

    let isBattlePhaseIdle (state: DuelState) =
        BoardQueries.isBattlePhaseIdle state.Board

    let isBattlePhaseIdleFromGameState (state: GameState) =
        BoardQueries.isBattlePhaseIdle (boardFromGameState state)

    let spellTrapZoneCount = BoardQueries.spellTrapZoneCount

    let isSpellTrapZoneEmpty (zones: PlayerZones) (zoneIndex: int) =
        zones
        |> CardDataProjection.ofPlayerZones
        |> fun boardZones -> BoardQueries.isSpellTrapZoneEmpty boardZones zoneIndex

    let allSpellTrapZonesEmpty (zones: PlayerZones) =
        zones
        |> CardDataProjection.ofPlayerZones
        |> BoardQueries.allSpellTrapZonesEmpty

    let isFieldZoneEmpty (zones: PlayerZones) =
        zones
        |> CardDataProjection.ofPlayerZones
        |> BoardQueries.isFieldZoneEmpty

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

    let equippedTo (state: DuelState) (equipCardId: CardId) : CardId option =
        BoardQueries.equippedTo state.Board equipCardId
        |> Option.orElseWith (fun () -> equippedToInDuelZones state.Zones equipCardId)

    let equippedToFromGameState (state: GameState) (equipCardId: CardId) : CardId option =
        BoardQueries.equippedTo (boardFromGameState state) equipCardId

    let equipsOnMonster (state: DuelState) (monsterCardId: CardId) : CardId list =
        let fromBoard = BoardQueries.equipsOnMonster state.Board monsterCardId

        if List.isEmpty fromBoard then
            equipsOnMonsterInDuelZones state.Zones monsterCardId
        else
            fromBoard

    let equipsOnMonsterFromGameState (state: GameState) (monsterCardId: CardId) : CardId list =
        BoardQueries.equipsOnMonster (boardFromGameState state) monsterCardId

    let answeringPlayerZonesFromGameState (state: GameState) = state.Zones.[state.AnsweringPlayer]

    let playerTurnFromGameState (state: GameState) = BoardQueries.playerTurn (boardFromGameState state)

    let playerTurnZonesFromGameState (state: GameState) = state.Zones.[state.PlayerTurn]
