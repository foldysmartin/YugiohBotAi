namespace YugiohBot.Console

open System
open YugiohBot.Duel
open YugiohBot.Duel.GameQueries

module internal Display =

    let private phaseLabel = function
        | DrawPhase -> "Draw Phase"
        | StandbyPhase -> "Standby Phase"
        | MainPhase1 -> "Main Phase 1"
        | BattlePhase _ -> "Battle Phase"
        | MainPhase2 -> "Main Phase 2"
        | EndPhase -> "End Phase"

    let private positionLabel = function
        | FaceUpAttack -> "Face-Up Attack"
        | FaceUpDefense -> "Face-Up Defense"
        | FaceDownDefense -> "Face-Down Defense"

    let private formatMonsterLine (zoneIndex: int) (fieldMonster: FieldMonster) : string =
        match fieldMonster.Card.info with
        | CardInfo.Monster (name, attack, defense, _) ->
            $"  [{zoneIndex}] \"{name}\" ATK {attack} / DEF {defense} ({positionLabel fieldMonster.Position})"
        | CardInfo.Other name ->
            $"  [{zoneIndex}] \"{name}\" ({positionLabel fieldMonster.Position})"

    let private formatMonsterZones (zones: PlayerZones) : string list =
        [ 0 .. 4 ]
        |> List.map (fun zoneIndex ->
            match zones.MonsterZones.[zoneIndex] with
            | Some fieldMonster -> formatMonsterLine zoneIndex fieldMonster
            | None -> $"  [{zoneIndex}] (empty)")

    let private formatHandDetail (zones: PlayerZones) : string list =
        zones.Hand
        |> List.map (fun card ->
            match card.info with
            | CardInfo.Monster (name, attack, defense, level) ->
                $"  - \"{name}\" L{level} ATK {attack} / DEF {defense}"
            | CardInfo.Other name -> $"  - \"{name}\"")

    let private formatGraveyard (zones: PlayerZones) : string =
        match zones.Graveyard with
        | [] -> "(empty)"
        | cards ->
            cards
            |> List.map (fun card ->
                match card.info with
                | CardInfo.Monster (name, _, _, _) -> $"\"{name}\""
                | CardInfo.Other name -> $"\"{name}\"")
            |> String.concat ", "

    let private cardDisplayName (card: Card) : string =
        match card.info with
        | CardInfo.Monster (name, _, _, _) -> name
        | CardInfo.Other name -> name

    let private formatLookedCards (humanPlayer: PlayerId) (state: GameState) : string list =
        match state.AdditionalVisibility with
        | None -> []
        | Some { lookedCards = []; visibleTo = _ } -> []
        | Some { lookedCards = lookedCards; visibleTo = visibleTo } when visibleTo = humanPlayer ->
            lookedCards |> List.map (fun card -> $"  [looked] \"{cardDisplayName card}\"")
        | Some { lookedCards = lookedCards; visibleTo = _ } ->
            [ $"  Opponent is reordering {lookedCards.Length} looked card(s)" ]

    let formatBoard (humanPlayer: PlayerId) (state: GameState) : string =
        let opponentPlayer = opponent humanPlayer
        let humanZones = state.Zones.[humanPlayer]
        let opponentZones = state.Zones.[opponentPlayer]
        let humanLp = state.LifePoints.[humanPlayer]
        let opponentLp = state.LifePoints.[opponentPlayer]
        let turnOwner = if state.ActivePlayer = humanPlayer then "Your turn" else "Opponent's turn"

        let lines =
            [ $"=== {turnOwner} | Turn {state.TurnNumber} | {phaseLabel state.Phase} ==="
              $"LP: You {humanLp} | Opponent {opponentLp}"
              ""
              "Your monsters (zones 0-4):"
              yield! formatMonsterZones humanZones
              ""
              "Opponent monsters (zones 0-4):"
              yield! formatMonsterZones opponentZones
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
              yield! formatLookedCards humanPlayer state
              $"Your graveyard: {formatGraveyard humanZones}"
              $"Opponent graveyard: {formatGraveyard opponentZones}" ]

        lines |> String.concat Environment.NewLine

    let formatAction humanPlayer state action =
        ActionLabels.formatAction humanPlayer state action

    let formatActionWithoutState action =
        ActionLabels.formatActionWithoutState action
