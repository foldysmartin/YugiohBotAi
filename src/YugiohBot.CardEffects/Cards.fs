namespace YugiohBot.CardEffects

module internal Cards =

    open YugiohBot.Duel

    let private monsterApply (card: Card) (state: GameState) (action: CardAction) : Result<ActionResolution, GameError> =
        match action with
        | CardAction.DeclareNormalSummon ->
            Summon.declareNormalSummon state card
        | CardAction.DeclareNormalSet ->
            Summon.declareNormalSet state card
        | CardAction.FlipSummon ->
            Position.validateFlipSummon state card
        | CardAction.ChangePosition ->
            Position.validateChangePosition state card
        | CardAction.Attack target ->
            Battle.validateAttack state card target

    let private monsterActions (card: Card) (state: GameState) : CardAction list =
        match card.info with
        | CardInfo.Monster _ ->
            Summon.summonActions state card
            @ Position.positionActions state card
            @ Battle.battleActions state card
        | _ -> []

    let monsterCard name attack defense level : Card =
        let cardRef = ref Unchecked.defaultof<Card>

        cardRef :=
            {
                id = System.Guid.NewGuid()
                info = CardInfo.Monster (name, attack, defense, level)
                actions = fun state -> monsterActions !cardRef state
                apply = fun state action -> monsterApply !cardRef state action
            }

        !cardRef
