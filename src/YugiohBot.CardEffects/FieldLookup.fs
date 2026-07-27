namespace YugiohBot.CardEffects

module internal FieldLookup =

    open YugiohBot.Board

    open YugiohBot.Duel
    let fieldMonsterForCard (state: Board.BoardState) (card: Card) : (int * Board.FieldMonster) option =
        match BoardQueries.findCardLocation state card.Data.id with
        | Some (BoardQueries.OnField (player, FieldZone.MonsterZone zoneIndex)) when player = BoardQueries.playerTurn state ->
            match BoardQueries.playerTurnZones state |> fun zones -> zones.MonsterZones.[zoneIndex] with
            | Some monster when monster.Card.id = card.Data.id -> Some (zoneIndex, monster)
            | _ -> None
        | _ -> None
