namespace YugiohBot.CardEffects

module internal MonsterDraftSummonImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let cannotNormalSummonOrSetLayer (card: Card) : Card =
        { card with
            Effects =
                { card.Effects with
                    canNormalSummon = fun _ -> false
                    canSet = fun _ -> false } }

    let private zoneIndicesFreedByTribute (zones: Board.PlayerZones) (tributedCardId: CardId) : int list =
        zones.MonsterZones
        |> ZoneRow.indexed
        |> List.choose (fun (zoneIndex, fieldMonster) ->
            if fieldMonster.Card.id = tributedCardId then Some zoneIndex else None)

    let private eligibleDestinationZonesAfterTribute (state: Board.BoardState) (tributeCardId: CardId) : int list =
        let zones = BoardQueries.answeringPlayerZones state.PlayerTurn state
        let emptyZones = ZoneRow.emptyIndices zones.MonsterZones
        let freedZones = zoneIndicesFreedByTribute zones tributeCardId
        List.distinct (emptyZones @ freedZones)

    let private canReachSpecialSummon (state: Board.BoardState) (filter: Filter) : bool =
        filter state
        |> List.exists (fun fieldMonster ->
            eligibleDestinationZonesAfterTribute state fieldMonster.Card.id
            |> List.isEmpty
            |> not)

    let private canSpecialSummonByTributing (card: Card) (filter: Filter) (state: Board.BoardState) : bool =
        match card.Data.info, BoardQueries.findCardLocation state card.Data.id with
        | CardInfo.Monster _, Some (BoardQueries.InHand player) when player = state.PlayerTurn ->
            canReachSpecialSummon state filter
        | _ -> false

    let specialSummonByTributingLayer (filter: Filter) (card: Card) : Card =
        { card with
            Effects =
                { card.Effects with
                    canSpecialSummon = fun state -> canSpecialSummonByTributing card filter state
                    specialSummonTributes = filter } }
