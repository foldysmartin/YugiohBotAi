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

    // Each tribute frees its own monster zone, so enough monsters on the field always leave a zone to
    // summon into; a summon without tributes needs an empty zone.
    let private canReachResolved (state: Board.BoardState) (card: Card) : bool =
        match card.Data.info with
        | CardInfo.Monster (_, _, _, level, _, _) ->
            let monsterZones = (getActiveZones state).MonsterZones

            match tributeCountForLevel level with
            | 0 -> ZoneRow.emptyIndices monsterZones |> List.isEmpty |> not
            | tributeCount -> List.length (ZoneRow.indexed monsterZones) >= tributeCount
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
