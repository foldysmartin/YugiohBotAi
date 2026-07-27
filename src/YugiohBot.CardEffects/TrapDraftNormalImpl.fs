namespace YugiohBot.CardEffects

module internal TrapDraftNormalImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let private opponentOf = function
        | Player1 -> Player2
        | Player2 -> Player1

    let damagePerOpponentMonsterLayer (damagePerMonster: int) (card: Card) : Card =
        let innerTrigger = card.Effects.triggerEffect

        { card with
            Effects =
                { card.Effects with
                    triggerEffect =
                        fun state event ->
                            match event with
                            | Activated (cardId, _, _) when cardId = card.Data.id ->
                                ActionResolution.Resolvable (fun resolveState ->
                                    match TrapCards.controllerOf resolveState card.Data.id with
                                    | None -> [ Destroyed card.Data.id ]
                                    | Some controller ->
                                        let count = TrapCards.opponentMonsterCount resolveState controller
                                        let damage = count * damagePerMonster
                                        let opponent = opponentOf controller

                                        [
                                            if damage > 0 then
                                                yield LifePointsLost (opponent, damage)
                                            yield Destroyed card.Data.id
                                        ])
                            | _ -> innerTrigger state event } }
