namespace YugiohBot.CardEffects

module internal AttackEligibility =

    open YugiohBot.Board
    open YugiohBot.ValueObjects

    open YugiohBot.Duel
    let canAttack (state: Board.BoardState) (card: Card) : bool =
        if not (BoardQueries.isBattlePhaseIdle state) then
            false
        else
            match FieldLookup.fieldMonsterForCard state card with
            | None -> false
            | Some (_, monster) ->
                monster.Position = FaceUpAttack
                && monster.AttackedOnTurn <> Some (Positive.value state.TurnNumber)
