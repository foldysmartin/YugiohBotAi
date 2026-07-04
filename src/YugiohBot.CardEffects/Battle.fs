namespace YugiohBot.CardEffects

module internal Battle =

    open YugiohBot.Duel

    let private fieldMonsterForCard (state: GameState) (card: Card) : (int * FieldMonster) option =
        match GameQueries.findCardLocation state card.id with
        | InMonsterZone (player, zoneIndex) when player = GameQueries.activePlayer state ->
            match GameQueries.activePlayerZones state |> fun zones -> zones.MonsterZones.[zoneIndex] with
            | Some monster when monster.Card.id = card.id -> Some (zoneIndex, monster)
            | _ -> None
        | _ -> None

    let private canAttack (state: GameState) (monster: FieldMonster) =
        monster.Position = FaceUpAttack
        && monster.AttackedOnTurn <> Some state.TurnNumber

    let private findDefender (state: GameState) (defenderCardId: CardId) : Result<FieldMonster, GameError> =
        let activePlayer = GameQueries.activePlayer state
        let defenderPlayer = GameQueries.opponent activePlayer

        match GameQueries.findCardLocation state defenderCardId with
        | InMonsterZone (player, _) when player = activePlayer ->
            Error (CannotAttackOwnMonster defenderCardId)
        | InMonsterZone (player, zoneIndex) when player = defenderPlayer ->
            match state.Zones.[player].MonsterZones.[zoneIndex] with
            | Some defender -> Ok defender
            | None -> Error (DefenderNotFound defenderCardId)
        | InMonsterZone _ -> Error (DefenderNotFound defenderCardId)
        | _ -> Error (DefenderNotFound defenderCardId)

    let private atkVsAtkEvents
        (attackerId: CardId)
        (defenderId: CardId)
        (defenderPlayer: PlayerId)
        (activePlayer: PlayerId)
        (atkA: int)
        (atkD: int)
        : Events =
        let declared = [ DeclaredAttack (attackerId, AttackTarget.Monster defenderId) ]

        if atkA > atkD then
            declared @ [ Destroyed defenderId; LifePointsLost (defenderPlayer, atkA - atkD) ]
        elif atkA < atkD then
            declared @ [ Destroyed attackerId; LifePointsLost (activePlayer, atkD - atkA) ]
        else
            declared @ [ Destroyed defenderId; Destroyed attackerId ]

    let private atkVsDefEvents
        (attackerId: CardId)
        (defenderId: CardId)
        (activePlayer: PlayerId)
        (atkA: int)
        (defD: int)
        : Events =
        let declared = [ DeclaredAttack (attackerId, AttackTarget.Monster defenderId) ]

        if atkA > defD then
            declared @ [ Destroyed defenderId ]
        else
            declared @ [ LifePointsLost (activePlayer, defD - atkA) ]

    let validateAttack (state: GameState) (card: Card) (target: AttackTarget) : Result<ActionResolution, GameError> =
        match fieldMonsterForCard state card with
        | None -> Error (CardNotOnField card.id)
        | Some (zoneIndex, attacker) ->
            if attacker.Position <> FaceUpAttack then
                Error (AttackerNotInAttackPosition zoneIndex)
            elif attacker.AttackedOnTurn = Some state.TurnNumber then
                Error (MonsterAlreadyAttacked zoneIndex)
            else
                let atkA, _ = GameQueries.monsterStats attacker
                let activePlayer = GameQueries.activePlayer state
                let defenderPlayer = GameQueries.opponent activePlayer

                match target with
                | Direct ->
                    Ok (
                        ActionResolution.Resolved [
                            DeclaredAttack (card.id, Direct)
                            LifePointsLost (defenderPlayer, atkA)
                        ]
                    )
                | AttackTarget.Monster defenderCardId ->
                    match findDefender state defenderCardId with
                    | Error e -> Error e
                    | Ok defender ->
                        let defenderId = defender.Card.id

                        match defender.Position with
                        | FaceUpAttack ->
                            let atkD, _ = GameQueries.monsterStats defender
                            Ok (ActionResolution.Resolved (atkVsAtkEvents card.id defenderId defenderPlayer activePlayer atkA atkD))
                        | FaceUpDefense ->
                            let _, defD = GameQueries.monsterStats defender
                            Ok (ActionResolution.Resolved (atkVsDefEvents card.id defenderId activePlayer atkA defD))
                        | FaceDownDefense ->
                            let _, defD = GameQueries.monsterStats defender
                            Ok (ActionResolution.Resolved (atkVsDefEvents card.id defenderId activePlayer atkA defD))

    let battleActions (state: GameState) (card: Card) : CardAction list =
        if not (GameQueries.isBattlePhase state) then
            []
        else
            match fieldMonsterForCard state card with
            | None -> []
            | Some (_, attacker) when canAttack state attacker ->
                let opponent = GameQueries.opponent state.ActivePlayer
                let opponentZones = state.Zones.[opponent]

                let opponentMonsters =
                    opponentZones.MonsterZones
                    |> List.choose id
                    |> List.map (fun monster -> monster.Card.id)

                let monsterTargets =
                    opponentMonsters
                    |> List.map (fun defenderCardId ->
                        CardAction.Attack (AttackTarget.Monster defenderCardId))

                let directTarget =
                    if List.isEmpty opponentMonsters then
                        [ CardAction.Attack Direct ]
                    else
                        []

                monsterTargets @ directTarget
            | Some _ -> []
