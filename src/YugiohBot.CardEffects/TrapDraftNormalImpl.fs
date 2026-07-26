namespace YugiohBot.CardEffects

module internal TrapDraftNormalImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let private opponentOf = function
        | Player1 -> Player2
        | Player2 -> Player1

    let damagePerOpponentMonsterLayer (damagePerMonster: int) (card: Card) : Card =
        let innerTrigger = card.triggerEffect

        { card with
            triggerEffect =
                fun state event ->
                    match event with
                    | Activated cardId when cardId = card.id ->
                        ActionResolution.Resolvable (fun resolveState ->
                            match TrapCards.controllerOf resolveState card.id with
                            | None -> [ Destroyed card.id ]
                            | Some controller ->
                                let count = TrapCards.opponentMonsterCount resolveState controller
                                let damage = count * damagePerMonster
                                let opponent = opponentOf controller

                                [
                                    if damage > 0 then
                                        yield LifePointsLost (opponent, damage)
                                    yield Destroyed card.id
                                ])
                    | _ -> innerTrigger state event }
