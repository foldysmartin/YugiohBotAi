namespace YugiohBot.CardData

module internal Summon =

    open YugiohBot.Duel

    let private monsterZoneCount = 5

    let private isValidZoneIndex zoneIndex =
        zoneIndex >= 0 && zoneIndex < monsterZoneCount

    let private tryActivePlayerZones (state: GameState) =
        state.Zones |> Map.tryFind state.ActivePlayer

    let validateNormalSummon (state: GameState) (card: Card) (zoneIndex: int) : Result<Events, GameError> =
        if not (GameQueries.canNormalSummonOrSet state) then
            Error NormalSummonAlreadyUsed
        elif not (isValidZoneIndex zoneIndex) then
            Error (InvalidZoneIndex zoneIndex)
        else
            match card.info with
            | CardInfo.Monster _ ->
                match tryActivePlayerZones state with
                | None -> Error (InvalidZoneIndex zoneIndex)
                | Some zones ->
                    match zones.MonsterZones.[zoneIndex] with
                    | Some _ -> Error (ZoneOccupied zoneIndex)
                    | None -> Ok [ Summoned (card.id, zoneIndex) ]
            | _ -> Error (NotAMonster card.id)

    let validateNormalSet (state: GameState) (card: Card) (zoneIndex: int) : Result<Events, GameError> =
        if not (GameQueries.canNormalSummonOrSet state) then
            Error NormalSummonAlreadyUsed
        elif not (isValidZoneIndex zoneIndex) then
            Error (InvalidZoneIndex zoneIndex)
        else
            match card.info with
            | CardInfo.Monster _ ->
                match tryActivePlayerZones state with
                | None -> Error (InvalidZoneIndex zoneIndex)
                | Some zones ->
                    match zones.MonsterZones.[zoneIndex] with
                    | Some _ -> Error (ZoneOccupied zoneIndex)
                    | None -> Ok [ Set (card.id, zoneIndex) ]
            | _ -> Error (NotAMonster card.id)

    let summonActions (state: GameState) (card: Card) : CardAction list =
        match GameQueries.findCardLocation state card.id with
        | InHand player when player = GameQueries.activePlayer state ->
            match card.info with
            | CardInfo.Monster _ when GameQueries.canNormalSummonOrSet state ->
                match tryActivePlayerZones state with
                | None -> []
                | Some zones ->
                    GameQueries.emptyMonsterZoneIndices zones
                    |> List.collect (fun zoneIndex ->
                        [ CardAction.NormalSummon zoneIndex; CardAction.NormalSet zoneIndex ])
            | _ -> []
        | _ -> []
