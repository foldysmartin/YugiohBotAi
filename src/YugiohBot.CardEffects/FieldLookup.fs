namespace YugiohBot.CardEffects

module internal FieldLookup =

    open YugiohBot.Board

    open YugiohBot.Duel
    let fieldMonsterForCard (state: GameState) (card: Card) : (int * FieldMonster) option =
        match GameQueries.findCardLocationFromGameState state card.id with
        | OnField (player, FieldZone.MonsterZone zoneIndex) when player = GameQueries.playerTurnFromGameState state ->
            match GameQueries.playerTurnZonesFromGameState state |> fun zones -> zones.MonsterZones.[zoneIndex] with
            | Some monster when monster.Card.id = card.id -> Some (zoneIndex, monster)
            | _ -> None
        | _ -> None
