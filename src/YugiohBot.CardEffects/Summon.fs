namespace YugiohBot.CardEffects

module internal Summon =

    open YugiohBot.Board

    open YugiohBot.Duel
    let private tributeCountForLevel (level: int) : int =
        match level with
        | l when l <= 4 -> 0
        | 5 | 6 -> 1
        | _ -> 2

    let private getActiveZones (state: Board.BoardState) =
        BoardQueries.answeringPlayerZones state.PlayerTurn state

    let private zoneIndicesFreedByTributes (zones: Board.PlayerZones) (tributedCardIds: CardId list) : int list =
        zones.MonsterZones
        |> ZoneRow.indexed
        |> List.choose (fun (zoneIndex, fieldMonster) ->
            if List.contains fieldMonster.Card.id tributedCardIds then
                Some zoneIndex
            else
                None)

    let private eligibleDestinationZones (state: Board.BoardState) (tributedSoFar: CardId list) : int list =
        let zones = getActiveZones state
        let emptyZones = ZoneRow.emptyIndices zones.MonsterZones
        let freedZones = zoneIndicesFreedByTributes zones tributedSoFar
        List.distinct (emptyZones @ freedZones)

    let rec private chooseCombinations k items =
        match k, items with
        | 0, _ -> [ [] ]
        | _, [] -> []
        | k, item :: rest when k > 0 ->
            let withItem = chooseCombinations (k - 1) rest |> List.map (fun combo -> item :: combo)
            let withoutItem = chooseCombinations k rest
            withItem @ withoutItem
        | _ -> []

    let private canReachResolved (state: Board.BoardState) (card: Card) : bool =
        match card.Data.info with
        | CardInfo.Monster (_, _, _, level, _, _) ->
            let tributeCount = tributeCountForLevel level
            let zones = getActiveZones state
            let fieldMonsters = ZoneRow.indexed zones.MonsterZones

            if fieldMonsters.Length < tributeCount then
                false
            elif tributeCount = 0 then
                eligibleDestinationZones state [] |> List.isEmpty |> not
            elif tributeCount = 1 then
                fieldMonsters
                |> List.map (snd >> fun fieldMonster -> fieldMonster.Card.id)
                |> List.exists (fun tributeId ->
                    eligibleDestinationZones state [ tributeId ] |> List.isEmpty |> not)
            else
                let tributeIds =
                    fieldMonsters |> List.map (snd >> fun fieldMonster -> fieldMonster.Card.id)

                chooseCombinations 2 tributeIds
                |> List.exists (fun pair ->
                    eligibleDestinationZones state pair |> List.isEmpty |> not)
        | _ -> false

    let private isEligibleHandMonster (state: Board.BoardState) (card: Card) : bool =
        match card.Data.info, BoardQueries.findCardLocation state card.Data.id with
        | CardInfo.Monster _, Some (BoardQueries.InHand player) when player = state.PlayerTurn -> true
        | _ -> false

    let private canDeclare (state: Board.BoardState) (card: Card) : bool =
        BoardQueries.canNormalSummonOrSet state.PlayerTurn state
        && isEligibleHandMonster state card
        && canReachResolved state card

    let canNormalSummon (state: Board.BoardState) (card: Card) : bool =
        canDeclare state card

    let canNormalSet (state: Board.BoardState) (card: Card) : bool =
        canDeclare state card
