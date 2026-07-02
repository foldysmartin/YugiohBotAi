namespace YugiohBot.CardEffects

module internal Summon =

    open YugiohBot.Duel

    let private monsterZoneCount = 5

    let private isValidZoneIndex zoneIndex =
        zoneIndex >= 0 && zoneIndex < monsterZoneCount

    let private tryActivePlayerZones (state: GameState) =
        state.Zones |> Map.tryFind state.ActivePlayer

    let private tributeCountForLevel (level: int) : int =
        match level with
        | l when l <= 4 -> 0
        | 5 | 6 -> 1
        | _ -> 2

    let private validateTributeCount (level: int) (tributeCardIds: CardId list) : Result<unit, GameError> =
        let required = tributeCountForLevel level
        let actual = tributeCardIds.Length

        if required <> actual then
            Error (TributeError (WrongCount (required, actual)))
        else
            Ok ()

    let private validateTributeId (state: GameState) (cardId: CardId) (seen: Set<CardId>) : Result<Set<CardId>, GameError> =
        if Set.contains cardId seen then
            Error (TributeError (Duplicate cardId))
        else
            let activePlayer = GameQueries.activePlayer state

            match GameQueries.findCardLocation state cardId with
            | InMonsterZone (player, _) when player <> activePlayer ->
                Error (TributeError (OpponentMonster cardId))
            | InMonsterZone _ ->
                Ok (Set.add cardId seen)
            | InHand _ -> Error (TributeError (CardInHand cardId))
            | InGraveyard _ -> Error (TributeError (CardInGraveyard cardId))
            | InDeck _ -> Error (TributeError (CardInDeck cardId))
            | NotFound -> Error (TributeError (CardNotFound cardId))

    let private validateTributeIds (state: GameState) (tributeCardIds: CardId list) : Result<unit, GameError> =
        tributeCardIds
        |> List.fold
            (fun acc cardId ->
                acc
                |> Result.bind (fun seen -> validateTributeId state cardId seen))
            (Ok Set.empty)
        |> Result.map ignore

    let private isValidDestinationZone (zones: PlayerZones) (zoneIndex: int) (tributeCardIds: CardId list) : bool =
        match zones.MonsterZones.[zoneIndex] with
        | None -> true
        | Some fieldMonster -> List.contains fieldMonster.Card.id tributeCardIds

    let private validateSummonOrSet
        (state: GameState)
        (card: Card)
        (zoneIndex: int)
        (tributeCardIds: CardId list)
        (buildSuccessEvents: CardId list -> Events)
        : Result<Events, GameError> =
        if not (GameQueries.canNormalSummonOrSet state) then
            Error NormalSummonAlreadyUsed
        elif not (isValidZoneIndex zoneIndex) then
            Error (InvalidZoneIndex zoneIndex)
        else
            match card.info with
            | CardInfo.Monster (_, _, _, level) ->
                match validateTributeCount level tributeCardIds with
                | Error e -> Error e
                | Ok () ->
                    match validateTributeIds state tributeCardIds with
                    | Error e -> Error e
                    | Ok () ->
                        match tryActivePlayerZones state with
                        | None -> Error (InvalidZoneIndex zoneIndex)
                        | Some zones ->
                            if not (isValidDestinationZone zones zoneIndex tributeCardIds) then
                                Error (ZoneOccupied zoneIndex)
                            else
                                Ok (buildSuccessEvents tributeCardIds)
            | _ -> Error (NotAMonster card.id)

    let validateNormalSummon
        (state: GameState)
        (card: Card)
        (zoneIndex: int)
        (tributeCardIds: CardId list)
        : Result<Events, GameError> =
        validateSummonOrSet state card zoneIndex tributeCardIds (fun tributeIds ->
            (tributeIds |> List.map Tributed)
            @ [ Summoned (card.id, zoneIndex) ])

    let validateNormalSet
        (state: GameState)
        (card: Card)
        (zoneIndex: int)
        (tributeCardIds: CardId list)
        : Result<Events, GameError> =
        validateSummonOrSet state card zoneIndex tributeCardIds (fun tributeIds ->
            (tributeIds |> List.map Tributed)
            @ [ Set (card.id, zoneIndex) ])

    let rec private chooseCombinations k items =
        match k, items with
        | 0, _ -> [ [] ]
        | _, [] -> []
        | k, item :: rest when k > 0 ->
            let withItem = chooseCombinations (k - 1) rest |> List.map (fun combo -> item :: combo)
            let withoutItem = chooseCombinations k rest
            withItem @ withoutItem
        | _ -> []

    let private destinationZonesForTributes (zones: PlayerZones) (tributeMonsters: (int * FieldMonster) list) =
        let tributeZoneIndices = tributeMonsters |> List.map fst

        GameQueries.emptyMonsterZoneIndices zones @ tributeZoneIndices
        |> List.distinct

    let private summonActionsForTributes
        (zones: PlayerZones)
        (requiredTributes: int)
        : (CardId list * int) list =
        let fieldMonsters = GameQueries.monstersInZone zones

        if fieldMonsters.Length < requiredTributes then
            []
        else
            chooseCombinations requiredTributes fieldMonsters
            |> List.map (fun tributeMonsters ->
                let tributeCardIds = tributeMonsters |> List.map (snd >> fun m -> m.Card.id)
                let destinationZones = destinationZonesForTributes zones tributeMonsters
                tributeCardIds, destinationZones)
            |> List.collect (fun (tributeCardIds, destinationZones) ->
                destinationZones |> List.map (fun zoneIndex -> tributeCardIds, zoneIndex))

    let summonActions (state: GameState) (card: Card) : CardAction list =
        match GameQueries.findCardLocation state card.id with
        | InHand player when player = GameQueries.activePlayer state ->
            match card.info with
            | CardInfo.Monster (_, _, _, level) when GameQueries.canNormalSummonOrSet state ->
                match tryActivePlayerZones state with
                | None -> []
                | Some zones ->
                    if level <= 4 then
                        GameQueries.emptyMonsterZoneIndices zones
                        |> List.collect (fun zoneIndex ->
                            [ CardAction.NormalSummon (zoneIndex, []); CardAction.NormalSet (zoneIndex, []) ])
                    else
                        let requiredTributes = tributeCountForLevel level

                        summonActionsForTributes zones requiredTributes
                        |> List.collect (fun (tributeCardIds, zoneIndex) ->
                            [ CardAction.NormalSummon (zoneIndex, tributeCardIds)
                              CardAction.NormalSet (zoneIndex, tributeCardIds) ])
            | _ -> []
        | _ -> []
