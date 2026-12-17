namespace YugiohBot.Console

open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.PlayerView

module internal ActionLabels =

    let opponentOf = function
        | Player1 -> Player2
        | Player2 -> Player1

    let cardDisplayName (card: CardData) : string =
        match card.info with
        | CardInfo.Monster (name, _, _, _, _, _) -> name
        | CardInfo.Spell (name, _) | CardInfo.Trap (name, _) -> name

    /// Monsters the viewer can identify, with their owner and zone index.
    let fieldMonsters (state: PlayerState) : (PlayerId * int * CardData) list =
        let viewerMonsters =
            ZoneRow.indexed state.ViewerZones.MonsterZones
            |> List.map (fun (zoneIndex, slot) ->
                match slot with
                | ViewerMonster.Set card
                | ViewerMonster.FaceUp (card, _, _, _, _) -> state.Viewer, zoneIndex, card)

        let opponentMonsters =
            ZoneRow.indexed state.OpponentZones.MonsterZones
            |> List.choose (fun (zoneIndex, slot) ->
                match slot with
                | OpponentMonster.FaceDown -> None
                | OpponentMonster.Revealed card
                | OpponentMonster.FaceUp (card, _, _, _, _) -> Some (opponentOf state.Viewer, zoneIndex, card))

        viewerMonsters @ opponentMonsters

    let private visibleCards (state: PlayerState) : CardData list =
        let viewer = state.ViewerZones
        let opponent = state.OpponentZones

        let viewerSpellTrapCard = function
            | ViewerSpellTrap.Set (card, _)
            | ViewerSpellTrap.FaceUp (card, _) -> card

        let opponentSpellTrapCard = function
            | OpponentSpellTrap.FaceDown _ -> None
            | OpponentSpellTrap.Revealed (card, _)
            | OpponentSpellTrap.FaceUp (card, _) -> Some card

        viewer.Hand
        @ viewer.Graveyard
        @ viewer.Deck.Contents
        @ viewer.Deck.LookingAt
        @ (ZoneRow.choose (viewerSpellTrapCard >> Some) viewer.SpellTrapZones)
        @ (viewer.FieldZone |> Option.map viewerSpellTrapCard |> Option.toList)
        @ opponent.Graveyard
        @ opponent.Hand.Visible
        @ (ZoneRow.choose opponentSpellTrapCard opponent.SpellTrapZones)
        @ (opponent.FieldZone |> Option.bind opponentSpellTrapCard |> Option.toList)
        @ (fieldMonsters state |> List.map (fun (_, _, card) -> card))

    let findCard (state: PlayerState) (cardId: CardId) : CardData option =
        visibleCards state |> List.tryFind (fun card -> card.id = cardId)

    let private cardName (state: PlayerState) (cardId: CardId) : string =
        findCard state cardId |> Option.map cardDisplayName |> Option.defaultValue "?"

    let private possessive (humanPlayer: PlayerId) (owner: PlayerId) =
        if owner = humanPlayer then "your" else "opponent's"

    /// Face-down monsters the viewer cannot identify, keyed by the card id the legal attack targets name.
    /// The engine lists attack targets in zone order, so the first unidentifiable target is the
    /// lowest face-down zone, the next is the next one, and so on.
    let private hiddenMonsterZones (state: PlayerState) (legal: Action list) : (CardId * int) list =
        let faceDownZones =
            ZoneRow.indexed state.OpponentZones.MonsterZones
            |> List.choose (function
                | zoneIndex, OpponentMonster.FaceDown -> Some zoneIndex
                | _, OpponentMonster.Revealed _
                | _, OpponentMonster.FaceUp _ -> None)

        let unidentifiedTargets =
            legal
            |> List.choose (function
                | Attack (_, AttackTarget.Monster defenderCardId) when (findCard state defenderCardId).IsNone ->
                    Some defenderCardId
                | _ -> None)
            |> List.distinct

        let pairCount = min faceDownZones.Length unidentifiedTargets.Length
        List.zip (List.truncate pairCount unidentifiedTargets) (List.truncate pairCount faceDownZones)

    let private formatAttackTarget (humanPlayer: PlayerId) (state: PlayerState) (hidden: (CardId * int) list) (target: AttackTarget) : string =
        match target with
        | Direct -> "direct attack"
        | Monster defenderCardId ->
            match fieldMonsters state |> List.tryFind (fun (_, _, card) -> card.id = defenderCardId) with
            | Some (owner, zoneIndex, card) ->
                $"zone {zoneIndex} → {possessive humanPlayer owner} \"{cardDisplayName card}\""
            | None ->
                match List.tryFind (fun (cardId, _) -> cardId = defenderCardId) hidden with
                | Some (_, zoneIndex) ->
                    $"{possessive humanPlayer (opponentOf state.Viewer)} face-down monster [{zoneIndex}]"
                | None -> "unknown monster"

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

    let private formatLegalAction (humanPlayer: PlayerId) (state: PlayerState) (hidden: (CardId * int) list) (action: Action) : string =
        match action with
        | NormalSummon handCardId ->
            let name = cardName state handCardId
            $"Normal Summon \"{name}\""

        | Action.Set handCardId ->
            let name = cardName state handCardId
            $"Set \"{name}\""

        | SelectTarget target ->
            match target with
            | Card cardId ->
                match fieldMonsters state |> List.tryFind (fun (_, _, card) -> card.id = cardId) with
                | Some (owner, zoneIndex, card) ->
                    $"Select {possessive humanPlayer owner} \"{cardDisplayName card}\" in zone {zoneIndex}"
                | None ->
                    match List.tryFind (fun (hiddenId, _) -> hiddenId = cardId) hidden with
                    | Some (_, zoneIndex) ->
                        $"Select {possessive humanPlayer (opponentOf state.Viewer)} face-down monster [{zoneIndex}]"
                    | None -> $"Place \"{cardName state cardId}\" on deck top"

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

        | EnterBattlePhase -> "Enter Battle Phase"

        | EnterMainPhase2 -> "Enter Main Phase 2"

        | EnterEndPhase -> "Enter End Phase"

        | Attack (attackerCardId, target) ->
            let name = cardName state attackerCardId
            $"Attack with \"{name}\" → {formatAttackTarget humanPlayer state hidden target}"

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

    /// <summary>Labels each legal action for a human reading <paramref name="state"/>; possessives are relative to <paramref name="humanPlayer"/>.</summary>
    let formatActions (humanPlayer: PlayerId) (state: PlayerState) (legal: Action list) : string list =
        let hidden = hiddenMonsterZones state legal
        legal |> List.map (formatLegalAction humanPlayer state hidden)
