namespace YugiohBot.Console

open YugiohBot.Board
open YugiohBot.Duel

module internal ActionLabels =

    let private findFieldMonster (board: Board.BoardState) (cardId: CardId) : (PlayerId * int * Board.FieldMonster) option =
        BoardQueries.findFieldMonsterByCardId board cardId

    let private findCard (board: Board.BoardState) (cardId: CardId) : CardData option =
        let cardsInZones (zones: Board.PlayerZones) =
            zones.Hand
            @ zones.Graveyard
            @ zones.Deck
            @ (zones.MonsterZones |> List.choose (Option.map (fun fieldMonster -> fieldMonster.Card)))
            @ (zones.SpellTrapZones |> List.choose (Option.map (fun spellTrap -> spellTrap.Card)))
            @ (zones.FieldZone |> Option.map (fun fieldSpell -> fieldSpell.Card) |> Option.toList)

        let fromZones =
            board.Zones
            |> PlayerPair.toList
            |> List.tryPick (fun (_, zones) ->
                cardsInZones zones |> List.tryFind (fun card -> card.id = cardId))

        match fromZones with
        | Some card -> Some card
        | None ->
            board.AdditionalVisibility
            |> List.tryFind (fun entry -> entry.card.id = cardId)
            |> Option.map (fun entry -> entry.card)

    let private cardName (board: Board.BoardState) (cardId: CardId) : string =
        match findCard board cardId with
        | Some card ->
            match card.info with
            | CardInfo.Monster (name, _, _, _, _, _) -> name
            | CardInfo.Spell (name, _) | CardInfo.Trap (name, _) -> name
        | None -> "?"

    let private possessive (humanPlayer: PlayerId) (owner: PlayerId) =
        if owner = humanPlayer then "your" else "opponent's"

    let private formatAttackTarget (humanPlayer: PlayerId) (board: Board.BoardState) (target: AttackTarget) : string =
        match target with
        | Direct -> "direct attack"
        | Monster defenderCardId ->
            match findFieldMonster board defenderCardId with
            | Some (owner, zoneIndex, fieldMonster) ->
                match fieldMonster.Card.info with
                | CardInfo.Monster (name, _, _, _, _, _) ->
                    $"zone {zoneIndex} → {possessive humanPlayer owner} \"{name}\""
                | CardInfo.Spell (name, _) | CardInfo.Trap (name, _) ->
                    $"zone {zoneIndex} → {possessive humanPlayer owner} \"{name}\""
            | None -> $"unknown monster"

    let private shortCardId (cardId: CardId) : string =
        cardId.ToString("N").Substring(0, 8)

    let private formatAttackTargetWithoutState (target: AttackTarget) : string =
        match target with
        | Direct -> "direct"
        | Monster defenderCardId -> $"monster {shortCardId defenderCardId}"

    let private formatTargetWithoutState (target: Target) : string =
        match target with
        | Card cardId -> $"card {shortCardId cardId}"
        | Player Player1 -> "player 1"
        | Player Player2 -> "player 2"
        | Target.MonsterZone zoneIndex -> $"monster zone {zoneIndex}"
        | Target.SpellTrapZone zoneIndex -> $"spell/trap zone {zoneIndex}"

    let private formatTarget (humanPlayer: PlayerId) (board: Board.BoardState) (target: Target) : string =
        match target with
        | Card cardId ->
            let name = cardName board cardId
            $"\"{name}\""
        | Player player ->
            if player = humanPlayer then "yourself" else "opponent"
        | Target.MonsterZone zoneIndex -> $"monster zone {zoneIndex}"
        | Target.SpellTrapZone zoneIndex -> $"spell/trap zone {zoneIndex}"

    let formatActionWithoutState (action: Action) : string =
        match action with
        | NormalSummon handCardId ->
            $"Normal Summon card {shortCardId handCardId}"

        | Action.Set handCardId ->
            $"Set card {shortCardId handCardId}"

        | SelectTarget target ->
            $"Select target {formatTargetWithoutState target}"

        | FlipSummon cardId -> $"Flip Summon card {shortCardId cardId}"

        | ChangePosition cardId -> $"Change position of card {shortCardId cardId}"

        | EnterBattlePhase -> "Enter Battle Phase"

        | EnterMainPhase2 -> "Enter Main Phase 2"

        | EnterEndPhase -> "Enter End Phase"

        | Attack (attackerCardId, target) ->
            $"Attack with card {shortCardId attackerCardId} → {formatAttackTargetWithoutState target}"

        | Activate cardId ->
            $"Activate card {shortCardId cardId}"

        | SpecialSummon handCardId ->
            $"Special Summon card {shortCardId handCardId}"

        | Pass -> "Pass"

        | SelectSummonPosition position ->
            $"Select summon position {position}"

    let formatAction (humanPlayer: PlayerId) (board: Board.BoardState) (action: Action) : string =
        match action with
        | NormalSummon handCardId ->
            let name = cardName board handCardId
            $"Normal Summon \"{name}\""

        | Action.Set handCardId ->
            let name = cardName board handCardId
            $"Set \"{name}\""

        | SelectTarget target ->
            match target with
            | Card cardId ->
                match BoardQueries.findFieldMonsterByCardId board cardId with
                | Some (owner, zoneIndex, fieldMonster) ->
                    match fieldMonster.Card.info with
                    | CardInfo.Monster (name, _, _, _, _, _) ->
                        $"Select {possessive humanPlayer owner} \"{name}\" in zone {zoneIndex}"
                    | CardInfo.Spell (name, _) | CardInfo.Trap (name, _) ->
                        $"Select {possessive humanPlayer owner} \"{name}\" in zone {zoneIndex}"
                | None ->
                    let name = cardName board cardId

                    match target with
                    | Card _ -> $"Place \"{name}\" on deck top"
                    | _ -> $"Select {formatTarget humanPlayer board target}"

            | Player player ->
                if player = humanPlayer then
                    "Heal yourself (+200 LP)"
                else
                    "Heal opponent (+200 LP)"

            | Target.MonsterZone zoneIndex ->
                $"Select monster zone {zoneIndex}"

            | Target.SpellTrapZone zoneIndex ->
                $"Select spell/trap zone {zoneIndex}"

        | FlipSummon cardId ->
            let name = cardName board cardId
            $"Flip Summon \"{name}\""

        | ChangePosition cardId ->
            let name = cardName board cardId
            $"Change position of \"{name}\""

        | EnterBattlePhase -> "Enter Battle Phase"

        | EnterMainPhase2 -> "Enter Main Phase 2"

        | EnterEndPhase -> "Enter End Phase"

        | Attack (attackerCardId, target) ->
            let name = cardName board attackerCardId
            $"Attack with \"{name}\" → {formatAttackTarget humanPlayer board target}"

        | Activate cardId ->
            let name = cardName board cardId
            $"Activate \"{name}\""

        | SpecialSummon handCardId ->
            let name = cardName board handCardId
            $"Special Summon \"{name}\""

        | Pass -> "Pass"

        | SelectSummonPosition FaceUpAttack -> "Select summon position Face-Up Attack"

        | SelectSummonPosition FaceUpDefense -> "Select summon position Face-Up Defense"

        | SelectSummonPosition FaceDownDefense -> "Select summon position Face-Down Defense"
