namespace YugiohBot.CardEffects

module internal MonsterDraftSummonImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let cannotNormalSummonOrSetLayer (card: Card) : Card =
        { card with
            canNormalSummon = fun _ -> false
            canSet = fun _ -> false }

    let private zoneIndicesFreedByTribute (zones: PlayerZones) (tributedCardId: CardId) : int list =
        GameQueries.monstersInZone zones
        |> List.choose (fun (zoneIndex, fieldMonster) ->
            if fieldMonster.Card.id = tributedCardId then Some zoneIndex else None)

    let private eligibleDestinationZonesAfterTribute (state: GameState) (tributeCardId: CardId) : int list =
        let zones = GameQueries.answeringPlayerZonesFromGameState state
        let emptyZones = GameQueries.emptyMonsterZoneIndices zones
        let freedZones = zoneIndicesFreedByTribute zones tributeCardId
        List.distinct (emptyZones @ freedZones)

    let private canReachSpecialSummon (state: GameState) (filter: Filter) : bool =
        filter state
        |> List.exists (fun fieldMonster ->
            eligibleDestinationZonesAfterTribute state fieldMonster.Card.id
            |> List.isEmpty
            |> not)

    let private canSpecialSummonByTributing (card: Card) (filter: Filter) (state: GameState) : bool =
        match card.info, GameQueries.findCardLocationFromGameState state card.id with
        | CardInfo.Monster _, InHand player when player = state.AnsweringPlayer ->
            canReachSpecialSummon state filter
        | _ -> false

    let specialSummonByTributingLayer (filter: Filter) (card: Card) : Card =
        { card with
            canSpecialSummon = fun state -> canSpecialSummonByTributing card filter state
            specialSummonTributes = filter }
