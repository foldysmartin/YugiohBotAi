namespace YugiohBot.Console

open YugiohBot.Duel

module internal ActionLabels =

    let private findFieldMonster (state: GameState) (cardId: CardId) : (PlayerId * int * FieldMonster) option =
        state.Zones
        |> Map.toList
        |> List.tryPick (fun (player, zones) ->
            zones.MonsterZones
            |> List.mapi (fun index monster ->
                monster
                |> Option.bind (fun fieldMonster ->
                    if fieldMonster.Card.id = cardId then Some (player, index, fieldMonster) else None))
            |> List.tryPick id)

    let private findCard (state: GameState) (cardId: CardId) : Card option =
        let cardsInZones (zones: PlayerZones) =
            zones.Hand
            @ zones.Graveyard
            @ zones.Deck
            @ (zones.MonsterZones |> List.choose (Option.map (fun fieldMonster -> fieldMonster.Card)))

        state.Zones
        |> Map.toList
        |> List.tryPick (fun (_, zones) ->
            cardsInZones zones |> List.tryFind (fun card -> card.id = cardId))

    let private cardName (state: GameState) (cardId: CardId) : string =
        match findCard state cardId with
        | Some card ->
            match card.info with
            | CardInfo.Monster (name, _, _, _) -> name
            | CardInfo.Other name -> name
        | None -> "?"

    let private formatTributes (state: GameState) (tributeCardIds: CardId list) : string =
        tributeCardIds
        |> List.map (fun cardId -> $"\"{cardName state cardId}\"")
        |> String.concat ", "

    let private possessive (humanPlayer: PlayerId) (owner: PlayerId) =
        if owner = humanPlayer then "your" else "opponent's"

    let private formatAttackTarget (humanPlayer: PlayerId) (state: GameState) (target: AttackTarget) : string =
        match target with
        | Direct -> "direct attack"
        | Monster defenderCardId ->
            match findFieldMonster state defenderCardId with
            | Some (owner, zoneIndex, fieldMonster) ->
                match fieldMonster.Card.info with
                | CardInfo.Monster (name, _, _, _) ->
                    $"zone {zoneIndex} → {possessive humanPlayer owner} \"{name}\""
                | CardInfo.Other name ->
                    $"zone {zoneIndex} → {possessive humanPlayer owner} \"{name}\""
            | None -> $"unknown monster"

    let private shortCardId (cardId: CardId) : string =
        cardId.ToString("N").Substring(0, 8)

    let private formatTributesWithoutState (tributeCardIds: CardId list) : string =
        tributeCardIds
        |> List.map shortCardId
        |> String.concat ", "

    let private formatAttackTargetWithoutState (target: AttackTarget) : string =
        match target with
        | Direct -> "direct"
        | Monster defenderCardId -> $"monster {shortCardId defenderCardId}"

    let formatActionWithoutState (action: GameAction) : string =
        match action with
        | NormalSummon (handCardId, zoneIndex, tributeCardIds) ->
            if List.isEmpty tributeCardIds then
                $"Normal Summon card {shortCardId handCardId} to zone {zoneIndex}"
            else
                $"Normal Summon card {shortCardId handCardId} to zone {zoneIndex} (tributes: {formatTributesWithoutState tributeCardIds})"

        | SetMonster (handCardId, zoneIndex, tributeCardIds) ->
            if List.isEmpty tributeCardIds then
                $"Set card {shortCardId handCardId} to zone {zoneIndex}"
            else
                $"Set card {shortCardId handCardId} to zone {zoneIndex} (tributes: {formatTributesWithoutState tributeCardIds})"

        | FlipMonster zoneIndex -> $"Flip Summon zone {zoneIndex}"

        | ChangePosition zoneIndex -> $"Change position of zone {zoneIndex}"

        | EnterBattlePhase -> "Enter Battle Phase"

        | EnterMainPhase2 -> "Enter Main Phase 2"

        | EnterEndPhase -> "Enter End Phase"

        | Attack (attackerZoneIndex, target) ->
            $"Attack from zone {attackerZoneIndex} → {formatAttackTargetWithoutState target}"

    let formatAction (humanPlayer: PlayerId) (state: GameState) (action: GameAction) : string =
        match action with
        | NormalSummon (handCardId, zoneIndex, tributeCardIds) ->
            let name = cardName state handCardId

            if List.isEmpty tributeCardIds then
                $"Normal Summon \"{name}\" to zone {zoneIndex}"
            else
                $"Normal Summon \"{name}\" to zone {zoneIndex} (tributes: {formatTributes state tributeCardIds})"

        | SetMonster (handCardId, zoneIndex, tributeCardIds) ->
            let name = cardName state handCardId

            if List.isEmpty tributeCardIds then
                $"Set \"{name}\" to zone {zoneIndex}"
            else
                $"Set \"{name}\" to zone {zoneIndex} (tributes: {formatTributes state tributeCardIds})"

        | FlipMonster zoneIndex -> $"Flip Summon zone {zoneIndex}"

        | ChangePosition zoneIndex -> $"Change position of zone {zoneIndex}"

        | EnterBattlePhase -> "Enter Battle Phase"

        | EnterMainPhase2 -> "Enter Main Phase 2"

        | EnterEndPhase -> "Enter End Phase"

        | Attack (attackerZoneIndex, target) ->
            $"Attack zone {attackerZoneIndex} → {formatAttackTarget humanPlayer state target}"
