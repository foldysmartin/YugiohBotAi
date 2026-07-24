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

            | CardInfo.Spell (name, _) | CardInfo.Trap (name, _) -> name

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



    let private formatTarget (humanPlayer: PlayerId) (state: GameState) (target: Target) : string =

        match target with

        | Card cardId ->

            let name = cardName state cardId

            $"\"{name}\""

        | Player player ->

            if player = humanPlayer then "yourself" else "opponent"

        | Target.MonsterZone zoneIndex -> $"monster zone {zoneIndex}"

        | Target.SpellTrapZone zoneIndex -> $"spell/trap zone {zoneIndex}"



    let private formatChangePhase (phase: Phase) : string =
        match phase with
        | BattlePhase BattleStep.Battle -> "Enter Battle Phase"
        | MainPhase2 -> "Enter Main Phase 2"
        | EndPhase -> "Enter End Phase"
        | other -> $"Change to {other}"



    let formatActionWithoutState (action: GameAction) : string =

        match action with

        | NormalSummon handCardId ->

            $"Normal Summon card {shortCardId handCardId}"



        | GameAction.Set handCardId ->

            $"Set card {shortCardId handCardId}"



        | SelectTarget target ->

            $"Select target {formatTargetWithoutState target}"



        | FlipSummon cardId -> $"Flip Summon card {shortCardId cardId}"



        | ChangePosition cardId -> $"Change position of card {shortCardId cardId}"



        | ChangePhase phase -> formatChangePhase phase



        | Attack (attackerCardId, target) ->

            $"Attack with card {shortCardId attackerCardId} → {formatAttackTargetWithoutState target}"



        | Activate cardId ->

            $"Activate card {shortCardId cardId}"



        | SpecialSummon handCardId ->

            $"Special Summon card {shortCardId handCardId}"



        | Pass -> "Pass"

        | SelectSummonPosition position ->

            $"Select summon position {position}"



    let formatAction (humanPlayer: PlayerId) (state: GameState) (action: GameAction) : string =

        match action with

        | NormalSummon handCardId ->

            let name = cardName state handCardId

            $"Normal Summon \"{name}\""



        | GameAction.Set handCardId ->

            let name = cardName state handCardId

            $"Set \"{name}\""



        | SelectTarget target ->

            match target with

            | Card cardId ->

                match GameQueries.findFieldMonsterByCardId state cardId with

                | Some (owner, zoneIndex, fieldMonster) ->

                    match fieldMonster.Card.info with

                    | CardInfo.Monster (name, _, _, _, _, _) ->

                        $"Select {possessive humanPlayer owner} \"{name}\" in zone {zoneIndex}"

                    | CardInfo.Spell (name, _) | CardInfo.Trap (name, _) ->

                        $"Select {possessive humanPlayer owner} \"{name}\" in zone {zoneIndex}"

                | None ->

                    let name = cardName state cardId

                    match target with

                    | Card _ -> $"Place \"{name}\" on deck top"

                    | _ -> $"Select {formatTarget humanPlayer state target}"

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

            let name = cardName state cardId

            $"Flip Summon \"{name}\""



        | ChangePosition cardId ->

            let name = cardName state cardId

            $"Change position of \"{name}\""



        | ChangePhase phase -> formatChangePhase phase



        | Attack (attackerCardId, target) ->

            let name = cardName state attackerCardId

            $"Attack with \"{name}\" → {formatAttackTarget humanPlayer state target}"



        | Activate cardId ->

            let name = cardName state cardId

            $"Activate \"{name}\""



        | SpecialSummon handCardId ->

            let name = cardName state handCardId

            $"Special Summon \"{name}\""



        | Pass -> "Pass"



        | SelectSummonPosition FaceUpAttack -> "Select summon position Face-Up Attack"



        | SelectSummonPosition FaceUpDefense -> "Select summon position Face-Up Defense"



        | SelectSummonPosition FaceDownDefense -> "Select summon position Face-Down Defense"

