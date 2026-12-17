namespace YugiohBot.Console

open System
open YugiohBot.Board
open YugiohBot.ValueObjects
open YugiohBot.PlayerView

module internal Display =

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

    let private faceDownLabel = "Face-Down"

    let private faceUpLabel = "Face-Up"

    let private positionLabel = function
        | FaceUpAttack -> "Face-Up Attack"
        | FaceUpDefense -> "Face-Up Defense"
        | FaceDownDefense -> "Face-Down Defense"

    let private spellTypeLabel = function
        | SpellType.Normal -> "Normal Spell"
        | SpellType.Field -> "Field Spell"
        | SpellType.Equip -> "Equip Spell"

    let private equippedSuffix (state: PlayerState) (equippedTo: CardId option) : string =
        equippedTo
        |> Option.bind (fun monsterCardId ->
            ActionLabels.fieldMonsters state
            |> List.tryFind (fun (_, _, card) -> card.id = monsterCardId))
        |> Option.map (fun (_, monsterZoneIndex, card) ->
            $" → \"{ActionLabels.cardDisplayName card}\" (zone {monsterZoneIndex})")
        |> Option.defaultValue ""

    let private spellTrapDescription (card: CardData) (positionLabel: string) : string =
        match card.info with
        | CardInfo.Spell (name, spellType) -> $"\"{name}\" ({spellTypeLabel spellType}, {positionLabel})"
        | CardInfo.Trap (name, _) -> $"\"{name}\" (Normal Trap, {positionLabel})"
        | CardInfo.Monster (name, _, _, _, _, _) -> $"\"{name}\" ({positionLabel})"

    let private viewerSpellTrapText (state: PlayerState) (slot: ViewerSpellTrap) : string =
        match slot with
        | ViewerSpellTrap.Set (card, _) -> spellTrapDescription card faceDownLabel
        | ViewerSpellTrap.FaceUp (card, equippedTo) ->
            spellTrapDescription card faceUpLabel + equippedSuffix state equippedTo

    let private opponentSpellTrapText (state: PlayerState) (slot: OpponentSpellTrap) : string =
        match slot with
        | OpponentSpellTrap.FaceDown _ -> "(face-down)"
        | OpponentSpellTrap.Revealed (card, _) -> spellTrapDescription card faceDownLabel
        | OpponentSpellTrap.FaceUp (card, equippedTo) ->
            spellTrapDescription card faceUpLabel + equippedSuffix state equippedTo

    let private zoneLines (describe: 'T -> string) (row: ZoneRow<'T>) : string list =
        ZoneRow.toList row
        |> List.mapi (fun zoneIndex slot ->
            match slot with
            | Some occupant -> $"  [{zoneIndex}] {describe occupant}"
            | None -> $"  [{zoneIndex}] (empty)")

    let private fieldZoneLines (describe: 'T -> string) (slot: 'T option) : string list =
        match slot with
        | Some occupant -> [ $"  {describe occupant}" ]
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

    let private monsterText (card: CardData) (position: Position) (attack: int) (defense: int) (modifications: Modification list) : string =
        match card.info with
        | CardInfo.Monster (name, printedAttack, printedDefense, _, _, _) ->
            let modificationSuffix = formatModifications modifications printedAttack printedDefense
            $"\"{name}\" ATK {attack} / DEF {defense}{modificationSuffix} ({positionLabel position})"
        | CardInfo.Spell (name, _) | CardInfo.Trap (name, _) -> $"\"{name}\" ({positionLabel position})"

    let private setMonsterText (card: CardData) : string =
        match card.info with
        | CardInfo.Monster (_, printedAttack, printedDefense, _, _, _) ->
            monsterText card FaceDownDefense printedAttack printedDefense []
        | CardInfo.Spell _ | CardInfo.Trap _ -> monsterText card FaceDownDefense 0 0 []

    let private viewerMonsterText (slot: ViewerMonster) : string =
        match slot with
        | ViewerMonster.Set card -> setMonsterText card
        | ViewerMonster.FaceUp (card, position, attack, defense, modifications) ->
            monsterText card position attack defense modifications

    let private opponentMonsterText (slot: OpponentMonster) : string =
        match slot with
        | OpponentMonster.FaceDown -> "(face-down monster)"
        | OpponentMonster.Revealed card -> setMonsterText card
        | OpponentMonster.FaceUp (card, position, attack, defense, modifications) ->
            monsterText card position attack defense modifications

    let private handCardDetail (card: CardData) : string =
        match card.info with
        | CardInfo.Monster (name, attack, defense, level, _, _) ->
            $"  - \"{name}\" L{level} ATK {attack} / DEF {defense}"
        | CardInfo.Spell (name, spellType) -> $"  - \"{name}\" ({spellTypeLabel spellType})"
        | CardInfo.Trap (name, _) -> $"  - \"{name}\" (Normal Trap)"

    let private formatGraveyard (graveyard: CardData list) : string =
        match graveyard with
        | [] -> "(empty)"
        | cards ->
            cards
            |> List.map (fun card -> $"\"{ActionLabels.cardDisplayName card}\"")
            |> String.concat ", "

    let private revealedOpponentCards (zones: OpponentZones) : CardData list =
        zones.Hand.Visible
        @ ZoneRow.choose (function OpponentMonster.Revealed card -> Some card | _ -> None) zones.MonsterZones
        @ ZoneRow.choose (function OpponentSpellTrap.Revealed (card, _) -> Some card | _ -> None) zones.SpellTrapZones
        @ (match zones.FieldZone with
           | Some (OpponentSpellTrap.Revealed (card, _)) -> [ card ]
           | _ -> [])

    let private formatLookedCards (state: PlayerState) : string list =
        let looked = state.ViewerZones.Deck.LookingAt |> List.map (fun card -> "looked", card)
        let revealed = revealedOpponentCards state.OpponentZones |> List.map (fun card -> "revealed", card)

        revealed @ looked
        |> List.map (fun (label, card) -> $"  [{label}] \"{ActionLabels.cardDisplayName card}\"")

    let private formatChain (state: PlayerState) : string list =
        if List.isEmpty state.ChainCardIds then
            []
        else
            let linkLines =
                state.ChainCardIds
                |> List.mapi (fun index cardId ->
                    let name =
                        ActionLabels.findCard state cardId
                        |> Option.map ActionLabels.cardDisplayName
                        |> Option.defaultValue "Unknown"

                    $"  CL{index + 1}: \"{name}\"")

            [ ""; $"Chain ({state.ChainCardIds.Length} link(s), resolve last first):"; yield! linkLines ]

    let formatBoard (state: PlayerState) : string =
        let viewer = state.ViewerZones
        let opponent = state.OpponentZones
        let turnOwner = if state.PlayerTurn = state.Viewer then "Your turn" else "Opponent's turn"

        let lines =
            [ $"=== {turnOwner} | Turn {Positive.value state.TurnNumber} | {phaseLabel state.Phase} ==="
              $"LP: You {PlayerPair.get state.Viewer state.LifePoints} | Opponent {PlayerPair.get (ActionLabels.opponentOf state.Viewer) state.LifePoints}"
              ""
              "Your monsters (zones 0-4):"
              yield! zoneLines viewerMonsterText viewer.MonsterZones
              ""
              "Opponent monsters (zones 0-4):"
              yield! zoneLines opponentMonsterText opponent.MonsterZones
              ""
              "Your spell/trap zones (zones 0-4):"
              yield! zoneLines (viewerSpellTrapText state) viewer.SpellTrapZones
              ""
              "Opponent spell/trap zones (zones 0-4):"
              yield! zoneLines (opponentSpellTrapText state) opponent.SpellTrapZones
              ""
              "Your field zone:"
              yield! fieldZoneLines (viewerSpellTrapText state) viewer.FieldZone
              ""
              "Opponent field zone:"
              yield! fieldZoneLines (opponentSpellTrapText state) opponent.FieldZone
              ""
              $"Your hand ({viewer.Hand.Length} cards):"
              yield!
                  if List.isEmpty viewer.Hand then
                      [ "  (empty)" ]
                  else
                      List.map handCardDetail viewer.Hand
              ""
              $"Opponent hand: {opponent.Hand.Count} cards (hidden)"
              $"Your deck: {viewer.Deck.Contents.Length} | Opponent deck: {opponent.DeckCount}"
              yield! formatLookedCards state
              $"Your graveyard: {formatGraveyard viewer.Graveyard}"
              $"Opponent graveyard: {formatGraveyard opponent.Graveyard}"
              yield! formatChain state ]

        lines |> String.concat Environment.NewLine

    let formatActionWithoutState action =
        ActionLabels.formatActionWithoutState action
