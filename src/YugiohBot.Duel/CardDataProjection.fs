namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>Projects game snapshots to board states and merges board updates while preserving effects.</summary>
module internal CardDataProjection =
    let ofCard (card: Card) : CardData = card.Data

    let ofCardList (cards: Card list) : CardData list =
        cards |> List.map ofCard

    let effectsOf (card: Card) : CardId * CardEffects = card.Data.id, card.Effects

    let effectsMap (cards: Card list) : Map<CardId, CardEffects> =
        cards
        |> List.map effectsOf
        |> Map.ofList

    let mergeEffects (into: Map<CardId, CardEffects>) (cards: Card list) : Map<CardId, CardEffects> =
        cards
        |> List.fold (fun map card -> Map.add card.Data.id card.Effects map) into

    let emptyEffects: Map<CardId, CardEffects> = Map.empty

    let inertEffects: CardEffects =
        {
            canNormalSummon = fun _ -> false
            canSet = fun _ -> false
            canAttack = fun _ -> false
            canActivate = fun _ -> false
            canSpecialSummon = fun _ -> false
            specialSummonTributes = fun _ -> []
            triggerEffect = fun _ _ -> ActionResolution.Resolvable (fun _ -> [])
            continuousEffect = fun _ -> ActionResolution.Resolvable (fun _ -> [])
        }

    let tryGetCard (effects: Map<CardId, CardEffects>) (data: CardData) : Card option =
        Map.tryFind data.id effects
        |> Option.map (fun cardEffects -> { Data = data; Effects = cardEffects })

    let requireCard (effects: Map<CardId, CardEffects>) (data: CardData) : Card =
        match tryGetCard effects data with
        | Some card -> card
        | None -> { Data = data; Effects = inertEffects }

    let ofGameStateBoardFields (state: GameState) : Board.BoardState =
        Board.create
            state.PlayerTurn
            state.TurnNumber
            state.Phase
            state.Zones
            state.LifePoints
        |> fun board ->
            { board with
                GameOver = state.GameOver
                Chain = state.Chain.CardIds
                AdditionalVisibility = state.AdditionalVisibility }

    // Align duel chain closures with authoritative board chain ids (LIFO order preserved).
    // Ids already present keep their resolve bodies; new ids get an inert placeholder until
    // registerActivation supplies the real body.
    let reconcileChain (pre: Chain) (boardChainIds: CardId list) : Chain =
        let resolveById =
            pre.Links
            |> List.fold
                (fun (map: Map<CardId, Board.BoardState -> Events>) (id, resolve) ->
                    if Map.containsKey id map then
                        map
                    else
                        Map.add id resolve map)
                Map.empty

        let inertResolve: Board.BoardState -> Events = fun _ -> []

        boardChainIds
        |> List.map (fun id ->
            match Map.tryFind id resolveById with
            | Some resolve -> id, resolve
            | None -> id, inertResolve)
        |> Chain.FromLinks

    let mergeBoardIntoGameState (pre: GameState) (board: Board.BoardState) : GameState =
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
            Zones = board.Zones
            LifePoints = board.LifePoints
            GameOver = board.GameOver
            PendingResolution = pre.PendingResolution
            Chain = reconcileChain pre.Chain board.Chain
            AdditionalVisibility = board.AdditionalVisibility
            Effects = pre.Effects
        }

    let applyBoardEvents (state: GameState) (events: Events) : Result<GameState, Board.BoardError> =
        let board = ofGameStateBoardFields state

        match Board.apply board events with
        | Error e -> Error e
        | Ok after -> Ok (mergeBoardIntoGameState state after)
