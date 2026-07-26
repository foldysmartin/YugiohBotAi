namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>Projects duel Card bundles to board CardData snapshots.</summary>
module internal CardDataProjection =
    let ofCard (card: Card) : CardData =
        { id = card.id; info = card.info }

    let ofCardList (cards: Card list) : CardData list =
        cards |> List.map ofCard

    let ofFieldMonster (monster: FieldMonster) : Board.FieldMonster =
        {
            Card = ofCard monster.Card
            Position = monster.Position
            SummonedOnTurn = monster.SummonedOnTurn
            PositionChangedOnTurn = monster.PositionChangedOnTurn
            AttackedOnTurn = monster.AttackedOnTurn
            Modifications = monster.Modifications
        }

    let ofFieldSpellTrap (spellTrap: FieldSpellTrap) : Board.FieldSpellTrap =
        {
            Card = ofCard spellTrap.Card
            Position = spellTrap.Position
            SetOnTurn = spellTrap.SetOnTurn
            EquippedTo = spellTrap.EquippedTo
            ActivatedOnTurn = spellTrap.ActivatedOnTurn
        }

    let ofPlayerZones (zones: PlayerZones) : Board.PlayerZones =
        {
            Deck = ofCardList zones.Deck
            Hand = ofCardList zones.Hand
            MonsterZones = zones.MonsterZones |> List.map (Option.map ofFieldMonster)
            SpellTrapZones = zones.SpellTrapZones |> List.map (Option.map ofFieldSpellTrap)
            FieldZone = zones.FieldZone |> Option.map ofFieldSpellTrap
            Graveyard = ofCardList zones.Graveyard
            NormalSummonOnTurn = zones.NormalSummonOnTurn
        }

    let ofZones (zones: Map<PlayerId, PlayerZones>) : Map<PlayerId, Board.PlayerZones> =
        zones
        |> Map.map (fun _ playerZones -> ofPlayerZones playerZones)

    let ofAdditionalVisibility (entry: AdditionalVisibility) : Board.AdditionalVisibility =
        {
            card = ofCard entry.card
            scope = entry.scope
        }

    let ofGameStateBoardFields (state: GameState) : Board.BoardState =
        Board.create
            state.PlayerTurn
            state.TurnNumber
            state.Phase
            (ofZones state.Zones)
            state.LifePoints
        |> fun board ->
            { board with
                GameOver = state.GameOver
                Chain = state.Chain.CardIds
                AdditionalVisibility = state.AdditionalVisibility |> List.map ofAdditionalVisibility }