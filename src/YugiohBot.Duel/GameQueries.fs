namespace YugiohBot.Duel

module internal GameQueriesImpl =

    open YugiohBot.Duel

    let opponent = function
        | Player1 -> Player2
        | Player2 -> Player1

    let activePlayer (state: GameState) = state.ActivePlayer

    let playerTurn (state: GameState) = state.PlayerTurn

    let activePlayerZones (state: GameState) = state.Zones.[state.ActivePlayer]

    let playerTurnZones (state: GameState) = state.Zones.[state.PlayerTurn]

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
            | Some zoneIndex -> InMonsterZone (player, zoneIndex)
            | None ->
                if zones.Graveyard |> List.exists (fun card -> card.id = cardId) then
                    InGraveyard player
                elif zones.Deck |> List.exists (fun card -> card.id = cardId) then
                    InDeck player
                else
                    NotFound

    let findCardLocation (state: GameState) (cardId: CardId) : CardLocation =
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

    let monstersInZone (zones: PlayerZones) =
        zones.MonsterZones
        |> List.mapi (fun index monster -> monster |> Option.map (fun fieldMonster -> index, fieldMonster))
        |> List.choose id

    let monsterStats (monster: FieldMonster) =
        match monster.Card.info with
        | CardInfo.Monster (_, attack, defense, _) -> attack, defense
        | _ -> 0, 0

    let canNormalSummonOrSet (state: GameState) =
        match state.Zones |> Map.tryFind state.ActivePlayer with
        | None -> false
        | Some zones -> zones.NormalSummonOnTurn <> Some state.TurnNumber

    let isMainPhase (state: GameState) =
        state.Phase = MainPhase1 || state.Phase = MainPhase2

    let isBattlePhase (state: GameState) =
        match state.Phase with
        | BattlePhase _ -> true
        | _ -> false

    let isBattlePhaseIdle (state: GameState) =
        state.Phase = BattlePhase BattleStep.Battle

    let findFieldMonsterByCardId (state: GameState) (cardId: CardId) : (PlayerId * int * FieldMonster) option =
        state.Zones
        |> Map.toList
        |> List.tryPick (fun (player, zones) ->
            zones.MonsterZones
            |> List.mapi (fun index monster ->
                monster
                |> Option.bind (fun fieldMonster ->
                    if fieldMonster.Card.id = cardId then Some (player, index, fieldMonster) else None))
            |> List.tryPick id)

    let findMonsterInPlayerZones (zones: PlayerZones) (cardId: CardId) : (int * FieldMonster) option =
        zones.MonsterZones
        |> List.mapi (fun index monster ->
            monster
            |> Option.bind (fun fieldMonster ->
                if fieldMonster.Card.id = cardId then Some (index, fieldMonster) else None))
        |> List.tryPick id
