namespace YugiohBot.CardEffects

module internal FieldLookup =

    open YugiohBot.Board

    open YugiohBot.Duel
    let fieldMonsterForCard (state: Board.BoardState) (card: Card) : (int * Board.FieldMonster) option =
        match BoardQueries.findCardLocation state card.Data.id with
        | Some (BoardQueries.OnField (player, FieldZone.MonsterZone zoneIndex)) when player = BoardQueries.playerTurn state ->
            (BoardQueries.playerTurnZones state).MonsterZones
            |> ZoneRow.tryFind (fun monster -> monster.Card.id = card.Data.id)
            |> Option.map (fun monster -> zoneIndex, monster)
        | _ -> None
