namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>Projects duel Card bundles to board CardData snapshots and merges board updates back.</summary>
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

    let private addCard (map: Map<CardId, Card>) (card: Card) =
        Map.add card.id card map

    let private addCardList (map: Map<CardId, Card>) (cards: Card list) =
        List.fold addCard map cards

    let private collectCards (state: GameState) : Map<CardId, Card> =
        let fromZones =
            state.Zones
            |> Map.toList
            |> List.fold
                (fun map (_, zones) ->
                    let map = addCardList map zones.Deck
                    let map = addCardList map zones.Hand
                    let map = addCardList map zones.Graveyard

                    let map =
                        zones.MonsterZones
                        |> List.choose id
                        |> List.fold (fun m monster -> addCard m monster.Card) map

                    let map =
                        zones.SpellTrapZones
                        |> List.choose id
                        |> List.fold (fun m spellTrap -> addCard m spellTrap.Card) map

                    match zones.FieldZone with
                    | Some fieldSpell -> addCard map fieldSpell.Card
                    | None -> map)
                Map.empty

        state.AdditionalVisibility
        |> List.fold (fun map entry -> addCard map entry.card) fromZones

    let private requireCard (cards: Map<CardId, Card>) (data: CardData) : Card =
        match Map.tryFind data.id cards with
        | Some card -> card
        | None ->
            // Board only rearranges existing instances; rebuild a shell if a snapshot was lost.
            {
                id = data.id
                info = data.info
                canNormalSummon = fun _ -> false
                canSet = fun _ -> false
                canAttack = fun _ -> false
                canActivate = fun _ -> false
                canSpecialSummon = fun _ -> false
                specialSummonTributes = fun _ -> []
                triggerEffect = fun _ _ -> ActionResolution.Resolvable (fun _ -> [])
                continuousEffect = fun _ -> ActionResolution.Resolvable (fun _ -> [])
            }

    let private toFieldMonster (cards: Map<CardId, Card>) (monster: Board.FieldMonster) : FieldMonster =
        {
            Card = requireCard cards monster.Card
            Position = monster.Position
            SummonedOnTurn = monster.SummonedOnTurn
            PositionChangedOnTurn = monster.PositionChangedOnTurn
            AttackedOnTurn = monster.AttackedOnTurn
            Modifications = monster.Modifications
        }

    let private toFieldSpellTrap (cards: Map<CardId, Card>) (spellTrap: Board.FieldSpellTrap) : FieldSpellTrap =
        {
            Card = requireCard cards spellTrap.Card
            Position = spellTrap.Position
            SetOnTurn = spellTrap.SetOnTurn
            EquippedTo = spellTrap.EquippedTo
            ActivatedOnTurn = spellTrap.ActivatedOnTurn
        }

    let private toPlayerZones (cards: Map<CardId, Card>) (zones: Board.PlayerZones) : PlayerZones =
        {
            Deck = zones.Deck |> List.map (requireCard cards)
            Hand = zones.Hand |> List.map (requireCard cards)
            MonsterZones = zones.MonsterZones |> List.map (Option.map (toFieldMonster cards))
            SpellTrapZones = zones.SpellTrapZones |> List.map (Option.map (toFieldSpellTrap cards))
            FieldZone = zones.FieldZone |> Option.map (toFieldSpellTrap cards)
            Graveyard = zones.Graveyard |> List.map (requireCard cards)
            NormalSummonOnTurn = zones.NormalSummonOnTurn
        }

    /// <summary>
    /// Writes board mechanical fields back onto a pre-image game state,
    /// reattaching effect bundles by card id.
    /// </summary>
    /// <remarks>
    /// Preserves pending resolution and open-chain resolve bodies. Syncs answering player to the
    /// new turn player when player turn advances. Does not replace chain links from board chain ids.
    /// </remarks>
    let mergeBoardIntoGameState (pre: GameState) (board: Board.BoardState) : GameState =
        let cards = collectCards pre

        let answeringPlayer =
            if board.PlayerTurn <> pre.PlayerTurn then
                board.PlayerTurn
            else
                pre.AnsweringPlayer

        {
            PlayerTurn = board.PlayerTurn
            AnsweringPlayer = answeringPlayer
            TurnNumber = board.TurnNumber
            Phase = board.Phase
            Zones = board.Zones |> Map.map (fun _ zones -> toPlayerZones cards zones)
            LifePoints = board.LifePoints
            GameOver = board.GameOver
            PendingResolution = pre.PendingResolution
            Chain = pre.Chain
            AdditionalVisibility =
                board.AdditionalVisibility
                |> List.map (fun entry ->
                    {
                        card = requireCard cards entry.card
                        scope = entry.scope
                    })
        }

    let applyBoardEvents (state: GameState) (events: Events) : GameState =
        let board = ofGameStateBoardFields state
        let after = Board.apply board events
        mergeBoardIntoGameState state after
