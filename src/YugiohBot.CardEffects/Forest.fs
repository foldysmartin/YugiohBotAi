namespace YugiohBot.CardEffects

module internal Forest =

    open YugiohBot.Duel

    let private forestBuffAmount = 200

    let private isEligibleType = function
        | Insect | Beast | Plant | BeastWarrior -> true
        | _ -> false

    let private eligibleFieldMonsters (state: GameState) =
        state.Zones
        |> Map.toList
        |> List.collect (fun (_, zones) ->
            zones.MonsterZones
            |> List.choose id
            |> List.filter (fun fieldMonster ->
                match fieldMonster.Card.info with
                | CardInfo.Monster (_, _, _, _, monsterType) -> isEligibleType monsterType
                | _ -> false))

    let private statIncreaseEvents (monsters: FieldMonster list) =
        monsters
        |> List.collect (fun fieldMonster ->
            let monsterId = fieldMonster.Card.id

            [ AttackIncreased (monsterId, forestBuffAmount)
              DefenseIncreased (monsterId, forestBuffAmount) ])

    let private statDecreaseEvents (monsters: FieldMonster list) =
        monsters
        |> List.collect (fun fieldMonster ->
            let monsterId = fieldMonster.Card.id

            [ AttackDecreased (monsterId, forestBuffAmount)
              DefenseDecreased (monsterId, forestBuffAmount) ])

    let private activate (state: GameState) (card: Card) : Result<ActionResolution, GameError> =
        let statEvents = statIncreaseEvents (eligibleFieldMonsters state)

        Ok (ActionResolution.Resolved (Activated card.id :: statEvents))

    let private wasActivatedOnField (state: GameState) (cardId: CardId) =
        match GameQueries.findCardLocation state cardId with
        | OnField (player, FieldSpellZone) ->
            match state.Zones.[player].FieldZone with
            | Some { Position = FaceUp; SetOnTurn = None } -> true
            | _ -> false
        | _ -> false

    let private destroy (state: GameState) (card: Card) : ActionResolution =
        let statEvents =
            if wasActivatedOnField state card.id then
                statDecreaseEvents (eligibleFieldMonsters state)
            else
                []

        ActionResolution.Resolved (SentToGraveyard card.id :: statEvents)

    let private continuousEffect (event: GameEvent) (_card: Card) : ActionResolution =
        match event with
        | Summoned (monsterId, _) | FlipSummoned monsterId | Flipped monsterId ->
            ActionResolution.Resolved [
                AttackIncreased (monsterId, forestBuffAmount)
                DefenseIncreased (monsterId, forestBuffAmount)
            ]
        | _ -> ActionResolution.Resolved []

    let forestCard () : Card =
        SpellCards.fieldSpellCard "Forest" activate destroy continuousEffect
