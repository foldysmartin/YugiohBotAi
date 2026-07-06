namespace YugiohBot.CardEffects

module internal AttackEligibility =

    open YugiohBot.Duel

    let fieldMonsterForCard (state: GameState) (card: Card) : (int * FieldMonster) option =
        match GameQueries.findCardLocation state card.id with
        | InMonsterZone (player, zoneIndex) when player = GameQueries.playerTurn state ->
            match GameQueries.playerTurnZones state |> fun zones -> zones.MonsterZones.[zoneIndex] with
            | Some monster when monster.Card.id = card.id -> Some (zoneIndex, monster)
            | _ -> None
        | _ -> None

    let canAttack (state: GameState) (card: Card) : bool =
        if not (GameQueries.isBattlePhaseIdle state) then
            false
        else
            match fieldMonsterForCard state card with
            | None -> false
            | Some (_, monster) ->
                monster.Position = FaceUpAttack
                && monster.AttackedOnTurn <> Some state.TurnNumber
