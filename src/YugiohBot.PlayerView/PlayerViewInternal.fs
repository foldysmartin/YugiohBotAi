namespace YugiohBot.PlayerView

open YugiohBot.Board
open YugiohBot.Board.Board
open YugiohBot.Duel
open YugiohBot.ValueObjects

module internal PlayerViewInternal =

    let private opponentOf =
        function
        | Player1 -> Player2
        | Player2 -> Player1

    let private isVisibleTo (viewer: PlayerId) (entry: AdditionalVisibility) =
        match entry.scope with
        | Public -> true
        | Private player -> player = viewer

    let private publiclyRevealedIds (board: BoardState) : Set<CardId> =
        board.AdditionalVisibility
        |> List.filter (fun entry -> entry.scope = Public)
        |> List.map (fun entry -> entry.card.id)
        |> Set.ofList

    /// Cards a player has pulled out of their own deck with a pending look, in entry order.
    let private privateLooks (player: PlayerId) (board: BoardState) : CardData list =
        board.AdditionalVisibility
        |> List.filter (fun entry -> entry.scope = Private player)
        |> List.map (fun entry -> entry.card)

    let private viewerMonster (monster: FieldMonster) : ViewerMonster =
        match monster.Position with
        | FaceDownDefense -> ViewerMonster.Set monster.Card
        | FaceUpAttack
        | FaceUpDefense ->
            let attack, defense = BoardQueries.monsterStats monster
            ViewerMonster.FaceUp (monster.Card, monster.Position, attack, defense, monster.Modifications)

    let private opponentMonster (revealed: Set<CardId>) (monster: FieldMonster) : OpponentMonster =
        match monster.Position with
        | FaceDownDefense when revealed.Contains monster.Card.id -> OpponentMonster.Revealed monster.Card
        | FaceDownDefense -> OpponentMonster.FaceDown
        | FaceUpAttack
        | FaceUpDefense ->
            let attack, defense = BoardQueries.monsterStats monster
            OpponentMonster.FaceUp (monster.Card, monster.Position, attack, defense, monster.Modifications)

    let private viewerSpellTrap (spellTrap: FieldSpellTrap) : ViewerSpellTrap =
        match spellTrap.Position with
        | FaceDown -> ViewerSpellTrap.Set (spellTrap.Card, spellTrap.SetOnTurn)
        | FaceUp -> ViewerSpellTrap.FaceUp (spellTrap.Card, spellTrap.EquippedTo)

    let private opponentSpellTrap (revealed: Set<CardId>) (spellTrap: FieldSpellTrap) : OpponentSpellTrap =
        match spellTrap.Position with
        | FaceDown when revealed.Contains spellTrap.Card.id ->
            OpponentSpellTrap.Revealed (spellTrap.Card, spellTrap.SetOnTurn)
        | FaceDown -> OpponentSpellTrap.FaceDown spellTrap.SetOnTurn
        | FaceUp -> OpponentSpellTrap.FaceUp (spellTrap.Card, spellTrap.EquippedTo)

    let private viewerDeck (viewer: PlayerId) (board: BoardState) (deck: CardData list) : ViewerDeck =
        {
            // Sorting by id hides the deck order, which the viewer must not learn.
            Contents = deck |> List.sortBy (fun card -> card.id)
            LookingAt = privateLooks viewer board
        }

    let private opponentHand (viewer: PlayerId) (board: BoardState) (hand: CardData list) : OpponentHand =
        let visibleIds =
            board.AdditionalVisibility
            |> List.filter (isVisibleTo viewer)
            |> List.map (fun entry -> entry.card.id)
            |> Set.ofList

        {
            Count = hand.Length
            Visible = hand |> List.filter (fun card -> visibleIds.Contains card.id)
        }

    let private viewerZones (viewer: PlayerId) (board: BoardState) : ViewerZones =
        let zones = PlayerPair.get viewer board.Zones

        {
            Hand = zones.Hand
            MonsterZones = ZoneRow.map viewerMonster zones.MonsterZones
            SpellTrapZones = ZoneRow.map viewerSpellTrap zones.SpellTrapZones
            FieldZone = Option.map viewerSpellTrap zones.FieldZone
            Graveyard = zones.Graveyard
            Deck = viewerDeck viewer board zones.Deck
        }

    let private opponentZones (viewer: PlayerId) (board: BoardState) : OpponentZones =
        let opponent = opponentOf viewer
        let zones = PlayerPair.get opponent board.Zones
        let revealed = publiclyRevealedIds board

        {
            Hand = opponentHand viewer board zones.Hand
            MonsterZones = ZoneRow.map (opponentMonster revealed) zones.MonsterZones
            SpellTrapZones = ZoneRow.map (opponentSpellTrap revealed) zones.SpellTrapZones
            FieldZone = Option.map (opponentSpellTrap revealed) zones.FieldZone
            Graveyard = zones.Graveyard
            DeckCount = zones.Deck.Length + (privateLooks opponent board).Length
        }

    let private normalSummonAvailable (board: BoardState) : PlayerPair<bool> =
        board.Zones
        |> PlayerPair.map (fun zones -> zones.NormalSummonOnTurn <> Some board.TurnNumber)

    /// The player whose zones hold the card now, or whose pending look holds it. Cards never change
    /// owner, so this is also whose deck a past PlacedOnDeckTop put the card on.
    let private cardOwner (board: BoardState) (cardId: CardId) : PlayerId option =
        match BoardQueries.findCardLocation board cardId with
        | Some (BoardQueries.InHand player)
        | Some (BoardQueries.InDeck player)
        | Some (BoardQueries.InGraveyard player)
        | Some (BoardQueries.OnField (player, _)) -> Some player
        | None ->
            board.AdditionalVisibility
            |> List.tryPick (fun entry ->
                match entry.scope with
                | Private player when entry.card.id = cardId -> Some player
                | Private _
                | Public -> None)

    /// The event as both players observed it; None for phase-entry and damage-timing events.
    /// No wildcard: a new board event must decide here whether and how it is observed.
    let private observedEvent (board: BoardState) (event: Event) : PlayerEvent option =
        match event with
        | Event.Drawn (player, count) -> Some (PlayerEvent.Drawn (player, count))
        | Event.Summoned (cardId, zone, player) -> Some (PlayerEvent.Summoned (cardId, zone, player))
        | Event.SpecialSummoned (cardId, zone, player, position) ->
            Some (PlayerEvent.SpecialSummoned (cardId, zone, player, position))
        | Event.Set (_, zone, player) -> Some (PlayerEvent.Set (zone, player))
        | Event.FlipSummoned cardId -> Some (PlayerEvent.FlipSummoned cardId)
        | Event.Flipped cardId -> Some (PlayerEvent.Flipped cardId)
        | Event.ChangedPosition cardId -> Some (PlayerEvent.ChangedPosition cardId)
        | Event.Tributed cardId -> Some (PlayerEvent.Tributed cardId)
        | Event.Activated (cardId, zone, player) -> Some (PlayerEvent.Activated (cardId, zone, player))
        | Event.Resolved cardId -> Some (PlayerEvent.Resolved cardId)
        | Event.DeclaredAttack (attackerCardId, target) -> Some (PlayerEvent.DeclaredAttack (attackerCardId, target))
        | Event.Destroyed cardId -> Some (PlayerEvent.Destroyed cardId)
        | Event.ReturnedToHand cardId -> Some (PlayerEvent.ReturnedToHand cardId)
        | Event.Equipped (equipCardId, monsterCardId) -> Some (PlayerEvent.Equipped (equipCardId, monsterCardId))
        | Event.ModificationApplied (monsterCardId, modification) ->
            Some (PlayerEvent.ModificationApplied (monsterCardId, modification))
        | Event.ModificationRemoved (monsterCardId, sourceCard) ->
            Some (PlayerEvent.ModificationRemoved (monsterCardId, sourceCard))
        | Event.Revealed cardId -> Some (PlayerEvent.Revealed cardId)
        | Event.Unrevealed cardId -> Some (PlayerEvent.Unrevealed cardId)
        | Event.LifePointsLost (player, amount) -> Some (PlayerEvent.LifePointsLost (player, amount))
        | Event.LifePointsGained (player, amount) -> Some (PlayerEvent.LifePointsGained (player, amount))
        | Event.LookedAtDeck (player, cardIds, sourceCardId) ->
            // Board.apply rejects an empty look, so a recorded look always has a positive count.
            Positive.tryCreate cardIds.Length
            |> Result.toOption
            |> Option.map (fun count -> PlayerEvent.LookedAtDeck (player, count, sourceCardId))
        | Event.PlacedOnDeckTop cardId -> cardOwner board cardId |> Option.map PlayerEvent.PlacedOnDeckTop
        | Event.TurnEnded -> Some PlayerEvent.TurnEnded
        | Event.GameOver (winner, reason) -> Some (PlayerEvent.GameOver (winner, reason))
        | Event.EnterDrawPhase
        | Event.EnterMainPhase1
        | Event.EnterBattlePhaseStart
        | Event.EnterBattleStep
        | Event.EnterBattlePhaseEnd
        | Event.EnterMainPhase2
        | Event.EnterEndPhase
        | Event.EnterStartOfDamageStep _
        | Event.EnterBeforeDamageCalculation _
        | Event.EnterDamageCalculation _
        | Event.EnterAfterDamageCalculation _
        | Event.EnterEndOfDamageStep _ -> None

    let private observedHistory (state: DuelState) : PlayerEvent list =
        Duel.eventHistory state |> List.choose (observedEvent state.Board)

    let project (viewer: PlayerId) (state: DuelState) : PlayerState =
        let board = state.Board

        {
            Viewer = viewer
            PlayerTurn = board.PlayerTurn
            TurnNumber = board.TurnNumber
            Phase = board.Phase
            LifePoints = board.LifePoints
            GameOver = board.GameOver
            ViewerZones = viewerZones viewer board
            OpponentZones = opponentZones viewer board
            ChainCardIds = board.Chain
            EventHistory = observedHistory state
            NormalSummonAvailable = normalSummonAvailable board
        }
