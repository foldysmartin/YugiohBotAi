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
            @ (zones.SpellTrapZones |> List.choose (Option.map (fun spellTrap -> spellTrap.Card)))
            @ (zones.FieldZone |> Option.map (fun fieldSpell -> fieldSpell.Card) |> Option.toList)

        let fromZones =
            state.Zones
            |> Map.toList
            |> List.tryPick (fun (_, zones) ->
                cardsInZones zones |> List.tryFind (fun card -> card.id = cardId))

        match fromZones with
        | Some card -> Some card
        | None ->
            match state.AdditionalVisibility with
            | Some { lookedCards = lookedCards } ->
                lookedCards |> List.tryFind (fun card -> card.id = cardId)
            | None -> None

    let private cardName (state: GameState) (cardId: CardId) : string =
        match findCard state cardId with
        | Some card ->
            match card.info with
            | CardInfo.Monster (name, _, _, _, _, _) -> name
            | CardInfo.Spell (name, _) -> name
        | None -> "?"

    let private possessive (humanPlayer: PlayerId) (owner: PlayerId) =
        if owner = humanPlayer then "your" else "opponent's"

    let private formatAttackTarget (humanPlayer: PlayerId) (state: GameState) (target: AttackTarget) : string =
        match target with
        | Direct -> "direct attack"
        | Monster defenderCardId ->
            match findFieldMonster state defenderCardId with
            | Some (owner, zoneIndex, fieldMonster) ->
                match fieldMonster.Card.info with
                | CardInfo.Monster (name, _, _, _, _, _) ->
                    $"zone {zoneIndex} → {possessive humanPlayer owner} \"{name}\""
                | CardInfo.Spell (name, _) ->
                    $"zone {zoneIndex} → {possessive humanPlayer owner} \"{name}\""
            | None -> $"unknown monster"

    let private shortCardId (cardId: CardId) : string =
        cardId.ToString("N").Substring(0, 8)

    let private formatAttackTargetWithoutState (target: AttackTarget) : string =
        match target with
        | Direct -> "direct"
        | Monster defenderCardId -> $"monster {shortCardId defenderCardId}"

    let formatActionWithoutState (action: GameAction) : string =
        match action with
        | NormalSummon handCardId ->
            $"Normal Summon card {shortCardId handCardId}"

        | SetMonster handCardId ->
            $"Set card {shortCardId handCardId}"

        | Tribute cardId ->
            $"Tribute card {shortCardId cardId}"

        | SelectZone zoneIndex ->
            $"Select zone {zoneIndex}"

        | FlipMonster zoneIndex -> $"Flip Summon zone {zoneIndex}"

        | ChangePosition zoneIndex -> $"Change position of zone {zoneIndex}"

        | EnterBattlePhase -> "Enter Battle Phase"

        | EnterMainPhase2 -> "Enter Main Phase 2"

        | EnterEndPhase -> "Enter End Phase"

        | Attack (attackerZoneIndex, target) ->
            $"Attack from zone {attackerZoneIndex} → {formatAttackTargetWithoutState target}"

        | PlaceDeckCard cardId ->
            $"Place card {shortCardId cardId} on deck top"

        | SetSpellTrap handCardId ->
            $"Set spell/trap card {shortCardId handCardId}"

        | Activate cardId ->
            $"Activate card {shortCardId cardId}"

        | SelectSpellTrapZone zoneIndex ->
            $"Select spell/trap zone {zoneIndex}"

        | SelectPlayer player ->
            match player with
            | Player1 -> "Heal player 1 (+200 LP)"
            | Player2 -> "Heal player 2 (+200 LP)"

        | SelectEquipTarget cardId ->
            $"Equip to card {shortCardId cardId}"

    let formatAction (humanPlayer: PlayerId) (state: GameState) (action: GameAction) : string =
        match action with
        | NormalSummon handCardId ->
            let name = cardName state handCardId
            $"Normal Summon \"{name}\""

        | SetMonster handCardId ->
            let name = cardName state handCardId
            $"Set \"{name}\""

        | Tribute cardId ->
            let name = cardName state cardId
            $"Tribute \"{name}\""

        | SelectZone zoneIndex ->
            $"Select zone {zoneIndex}"

        | FlipMonster zoneIndex -> $"Flip Summon zone {zoneIndex}"

        | ChangePosition zoneIndex -> $"Change position of zone {zoneIndex}"

        | EnterBattlePhase -> "Enter Battle Phase"

        | EnterMainPhase2 -> "Enter Main Phase 2"

        | EnterEndPhase -> "Enter End Phase"

        | Attack (attackerZoneIndex, target) ->
            $"Attack from zone {attackerZoneIndex} → {formatAttackTarget humanPlayer state target}"

        | PlaceDeckCard cardId ->
            let name = cardName state cardId
            $"Place \"{name}\" on deck top"

        | SetSpellTrap handCardId ->
            let name = cardName state handCardId
            $"Set \"{name}\" face-down"

        | Activate cardId ->
            let name = cardName state cardId
            $"Activate \"{name}\""

        | SelectSpellTrapZone zoneIndex ->
            $"Select spell/trap zone {zoneIndex}"

        | SelectPlayer player ->
            if player = humanPlayer then
                "Heal yourself (+200 LP)"
            else
                "Heal opponent (+200 LP)"

        | SelectEquipTarget cardId ->
            match GameQueries.findFieldMonsterByCardId state cardId with
            | Some (owner, zoneIndex, fieldMonster) ->
                match fieldMonster.Card.info with
                | CardInfo.Monster (name, _, _, _, _, _) ->
                    $"Equip to {possessive humanPlayer owner} \"{name}\" in zone {zoneIndex}"
                | CardInfo.Spell (name, _) ->
                    $"Equip to {possessive humanPlayer owner} \"{name}\" in zone {zoneIndex}"
            | None ->
                $"Equip to card {shortCardId cardId}"
