namespace YugiohBot.PlayerView

open YugiohBot.Board
open YugiohBot.Board.Board
open YugiohBot.Duel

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
            EventHistory = []
            NormalSummonAvailable = normalSummonAvailable board
        }
