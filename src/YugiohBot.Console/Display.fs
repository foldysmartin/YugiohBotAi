namespace YugiohBot.Console

open System
open YugiohBot.Board
open YugiohBot.ValueObjects
open YugiohBot.Duel

module internal Display =

    let private opponentOf = function
        | Player1 -> Player2
        | Player2 -> Player1

    let private phaseLabel = function
        | DrawPhase -> "Draw Phase"
        | StandbyPhase -> "Standby Phase"
        | MainPhase1 -> "Main Phase 1"
        | BattlePhase BattleStep.Start -> "Battle Phase (Start)"
        | BattlePhase BattleStep.Battle -> "Battle Phase"
        | BattlePhase (BattleStep.Damage _) -> "Battle Phase (Damage)"
        | BattlePhase BattleStep.End -> "Battle Phase (End)"
        | MainPhase2 -> "Main Phase 2"
        | EndPhase -> "End Phase"

    let private spellTrapPositionLabel = function
        | FaceDown -> "Face-Down"
        | FaceUp -> "Face-Up"

    let private positionLabel = function
        | FaceUpAttack -> "Face-Up Attack"
        | FaceUpDefense -> "Face-Up Defense"
        | FaceDownDefense -> "Face-Down Defense"

    let private formatSpellTrapLine (board: Board.BoardState) (zoneIndex: int) (spellTrap: Board.FieldSpellTrap) : string =
        let equippedSuffix =
            match spellTrap.EquippedTo with
            | None -> ""
            | Some monsterCardId ->
                match BoardQueries.findFieldMonsterByCardId board monsterCardId with
                | Some (_, monsterZoneIndex, fieldMonster) ->
                    match fieldMonster.Card.info with
                    | CardInfo.Monster (name, _, _, _, _, _) -> $" → \"{name}\" (zone {monsterZoneIndex})"
                    | _ -> ""
                | None -> ""

        match spellTrap.Card.info with
        | CardInfo.Spell (name, spellType) ->
            let spellTypeLabel =
                match spellType with
                | SpellType.Normal -> "Normal Spell"
                | SpellType.Field -> "Field Spell"
                | SpellType.Equip -> "Equip Spell"

            $"  [{zoneIndex}] \"{name}\" ({spellTypeLabel}, {spellTrapPositionLabel spellTrap.Position}){equippedSuffix}"
        | CardInfo.Trap (name, _) ->
            $"  [{zoneIndex}] \"{name}\" (Normal Trap, {spellTrapPositionLabel spellTrap.Position}){equippedSuffix}"
        | CardInfo.Monster (name, _, _, _, _, _) ->
            $"  [{zoneIndex}] \"{name}\" ({spellTrapPositionLabel spellTrap.Position}){equippedSuffix}"

    let private formatFieldZoneLine (spellTrap: Board.FieldSpellTrap) : string =
        match spellTrap.Card.info with
        | CardInfo.Spell (name, _) | CardInfo.Trap (name, _) ->
            $"  \"{name}\" ({spellTrapPositionLabel spellTrap.Position})"
        | CardInfo.Monster (name, _, _, _, _, _) ->
            $"  \"{name}\" ({spellTrapPositionLabel spellTrap.Position})"

    let private formatSpellTrapZones (board: Board.BoardState) (zones: Board.PlayerZones) : string list =
        ZoneRow.toList zones.SpellTrapZones
        |> List.mapi (fun zoneIndex slot ->
            match slot with
            | Some spellTrap -> formatSpellTrapLine board zoneIndex spellTrap
            | None -> $"  [{zoneIndex}] (empty)")

    let private formatFieldZone (zones: Board.PlayerZones) : string list =
        match zones.FieldZone with
        | Some fieldSpell -> [ formatFieldZoneLine fieldSpell ]
        | None -> [ "  (empty)" ]

    let private formatSigned (value: int) =
        if value >= 0 then $"+{value}" else $"{value}"

    let private formatModifications (modifications: Modification list) (baseAttack: int) (baseDefense: int) =
        if List.isEmpty modifications then
            ""
        else
            let hasSwap =
                modifications
                |> List.exists (function SwapAttackAndDefense _ -> true | _ -> false)

            let netAttack =
                modifications
                |> List.sumBy (function
                    | AttackIncrease (amount, _) -> amount
                    | AttackDecrease (amount, _) -> -amount
                    | _ -> 0)

            let netDefense =
                modifications
                |> List.sumBy (function
                    | DefenseIncrease (amount, _) -> amount
                    | DefenseDecrease (amount, _) -> -amount
                    | _ -> 0)

            let swapLabel = if hasSwap then " swapped" else ""
            $" (base {baseAttack}/{baseDefense}{swapLabel}, net {formatSigned netAttack}/{formatSigned netDefense})"

    let private formatMonsterLine (zoneIndex: int) (fieldMonster: Board.FieldMonster) : string =
        let effectiveAttack, effectiveDefense = BoardQueries.monsterStats fieldMonster

        match fieldMonster.Card.info with
        | CardInfo.Monster (name, printedAttack, printedDefense, _, _, _) ->
            let modificationSuffix =
                formatModifications fieldMonster.Modifications printedAttack printedDefense

            $"  [{zoneIndex}] \"{name}\" ATK {effectiveAttack} / DEF {effectiveDefense}{modificationSuffix} ({positionLabel fieldMonster.Position})"
        | CardInfo.Spell (name, _) | CardInfo.Trap (name, _) ->
            $"  [{zoneIndex}] \"{name}\" ({positionLabel fieldMonster.Position})"

    let private formatMonsterZones (zones: Board.PlayerZones) : string list =
        ZoneRow.toList zones.MonsterZones
        |> List.mapi (fun zoneIndex slot ->
            match slot with
            | Some fieldMonster -> formatMonsterLine zoneIndex fieldMonster
            | None -> $"  [{zoneIndex}] (empty)")

    let private formatHandDetail (zones: Board.PlayerZones) : string list =
        zones.Hand
        |> List.map (fun card ->
            match card.info with
            | CardInfo.Monster (name, attack, defense, level, _, _) ->
                $"  - \"{name}\" L{level} ATK {attack} / DEF {defense}"
            | CardInfo.Spell (name, spellType) ->
                let spellTypeLabel =
                    match spellType with
                    | SpellType.Normal -> "Normal Spell"
                    | SpellType.Field -> "Field Spell"
                    | SpellType.Equip -> "Equip Spell"

                $"  - \"{name}\" ({spellTypeLabel})"
            | CardInfo.Trap (name, _) ->
                $"  - \"{name}\" (Normal Trap)")

    let private formatGraveyard (zones: Board.PlayerZones) : string =
        match zones.Graveyard with
        | [] -> "(empty)"
        | cards ->
            cards
            |> List.map (fun card ->
                match card.info with
                | CardInfo.Monster (name, _, _, _, _, _) -> $"\"{name}\""
                | CardInfo.Spell (name, _) | CardInfo.Trap (name, _) -> $"\"{name}\"")
            |> String.concat ", "

    let private cardDisplayName (card: CardData) : string =
        match card.info with
        | CardInfo.Monster (name, _, _, _, _, _) -> name
        | CardInfo.Spell (name, _) | CardInfo.Trap (name, _) -> name

    let private formatLookedCards (humanPlayer: PlayerId) (board: Board.BoardState) : string list =
        let entries = board.AdditionalVisibility

        if List.isEmpty entries then
            []
        else
            let visibleToHuman =
                entries
                |> List.filter (fun entry ->
                    match entry.scope with
                    | Public -> true
                    | Private player -> player = humanPlayer)

            let opponentPrivate =
                entries
                |> List.filter (fun entry ->
                    match entry.scope with
                    | Private player when player <> humanPlayer -> true
                    | Public
                    | Private _ -> false)

            let humanLines =
                visibleToHuman
                |> List.map (fun entry ->
                    let label =
                        match entry.scope with
                        | Public -> "revealed"
                        | Private _ -> "looked"

                    $"  [{label}] \"{cardDisplayName entry.card}\"")

            let opponentLines =
                if List.isEmpty opponentPrivate then
                    []
                else
                    [ $"  Opponent is reordering {opponentPrivate.Length} looked card(s)" ]

            humanLines @ opponentLines

    let private findCardById (board: Board.BoardState) (cardId: CardId) : CardData option =
        board.Zones
        |> PlayerPair.toList
        |> List.tryPick (fun (_, zones) ->
            zones.Hand
            |> List.tryFind (fun card -> card.id = cardId)
            |> Option.orElse (
                zones.Deck |> List.tryFind (fun card -> card.id = cardId)
            )
            |> Option.orElse (
                zones.Graveyard |> List.tryFind (fun card -> card.id = cardId)
            )
            |> Option.orElse (
                zones.MonsterZones
                |> ZoneRow.tryFind (fun monster -> monster.Card.id = cardId)
                |> Option.map (fun monster -> monster.Card)
            )
            |> Option.orElse (
                zones.SpellTrapZones
                |> ZoneRow.tryFind (fun spellTrap -> spellTrap.Card.id = cardId)
                |> Option.map (fun spellTrap -> spellTrap.Card)
            )
            |> Option.orElse (
                match zones.FieldZone with
                | Some field when field.Card.id = cardId -> Some field.Card
                | _ -> None
            ))
        |> Option.orElse (
            board.AdditionalVisibility
            |> List.tryFind (fun entry -> entry.card.id = cardId)
            |> Option.map (fun entry -> entry.card)
        )

    let private formatChain (board: Board.BoardState) : string list =
        if List.isEmpty board.Chain then
            []
        else
            let linkLines =
                board.Chain
                |> List.mapi (fun index cardId ->
                    let name =
                        match findCardById board cardId with
                        | Some card -> cardDisplayName card
                        | None -> "Unknown"

                    $"  CL{index + 1}: \"{name}\"")

            [ ""; $"Chain ({board.Chain.Length} link(s), resolve last first):"; yield! linkLines ]

    let formatBoard (humanPlayer: PlayerId) (state: DuelState) : string =
        let board = state.Board
        let opponentPlayer = opponentOf humanPlayer
        let humanZones = PlayerPair.get humanPlayer board.Zones
        let opponentZones = PlayerPair.get opponentPlayer board.Zones
        let humanLp = PlayerPair.get humanPlayer board.LifePoints
        let opponentLp = PlayerPair.get opponentPlayer board.LifePoints
        let turnOwner =
            if Duel.answeringPlayer state = humanPlayer then "Your turn" else "Opponent's turn"

        let lines =
            [ $"=== {turnOwner} | Turn {Positive.value board.TurnNumber} | {phaseLabel board.Phase} ==="
              $"LP: You {humanLp} | Opponent {opponentLp}"
              ""
              "Your monsters (zones 0-4):"
              yield! formatMonsterZones humanZones
              ""
              "Opponent monsters (zones 0-4):"
              yield! formatMonsterZones opponentZones
              ""
              "Your spell/trap zones (zones 0-4):"
              yield! formatSpellTrapZones board humanZones
              ""
              "Opponent spell/trap zones (zones 0-4):"
              yield! formatSpellTrapZones board opponentZones
              ""
              "Your field zone:"
              yield! formatFieldZone humanZones
              ""
              "Opponent field zone:"
              yield! formatFieldZone opponentZones
              ""
              $"Your hand ({humanZones.Hand.Length} cards):"
              yield!
                  if List.isEmpty humanZones.Hand then
                      [ "  (empty)" ]
                  else
                      formatHandDetail humanZones
              ""
              $"Opponent hand: {opponentZones.Hand.Length} cards (hidden)"
              $"Your deck: {humanZones.Deck.Length} | Opponent deck: {opponentZones.Deck.Length}"
              yield! formatLookedCards humanPlayer board
              $"Your graveyard: {formatGraveyard humanZones}"
              $"Opponent graveyard: {formatGraveyard opponentZones}"
              yield! formatChain board ]

        lines |> String.concat Environment.NewLine

    let formatAction (humanPlayer: PlayerId) (state: DuelState) (action: Action) =
        ActionLabels.formatAction humanPlayer state.Board action

    let formatActionWithoutState action =
        ActionLabels.formatActionWithoutState action
