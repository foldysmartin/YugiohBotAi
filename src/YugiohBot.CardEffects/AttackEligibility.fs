namespace YugiohBot.CardEffects

module internal AttackEligibility =

    open YugiohBot.Board

    open YugiohBot.Duel
    let canAttack (state: GameState) (card: Card) : bool =
        if not (GameQueries.isBattlePhaseIdleFromGameState state) then
            false
        else
            match FieldLookup.fieldMonsterForCard state card with
            | None -> false
            | Some (_, monster) ->
                monster.Position = FaceUpAttack
                && monster.AttackedOnTurn <> Some state.TurnNumber
