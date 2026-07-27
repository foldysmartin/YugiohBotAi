namespace YugiohBot.Duel

module internal SummonPipeline =

    open YugiohBot.Board

    open YugiohBot.Duel
    type private ChainFinalEvent =
        | SummonToZone
        | SetToZone

    let private tributeCountForLevel (level: int) : int =
        match level with
        | l when l <= 4 -> 0
        | 5 | 6 -> 1
        | _ -> 2

    let private getActiveZones (state: GameState) =
        BoardQueries.answeringPlayerZones state.AnsweringPlayer (DuelStateAccess.boardOfGameState state)

    let private eligibleTributeTargets (state: GameState) : CardId list =
        getActiveZones state
        |> BoardQueries.monstersInZone
        |> List.map (snd >> fun fieldMonster -> fieldMonster.Card.id)

    let private zoneIndicesFreedByTributes (zones: Board.PlayerZones) (tributedCardIds: CardId list) : int list =
        BoardQueries.monstersInZone zones
        |> List.choose (fun (zoneIndex, fieldMonster) ->
            if List.contains fieldMonster.Card.id tributedCardIds then
                Some zoneIndex
            else
                None)

    let private eligibleDestinationZones (state: GameState) (tributedSoFar: CardId list) : int list =
        let zones = getActiveZones state
        let emptyZones = BoardQueries.emptyMonsterZoneIndices zones
        let freedZones = zoneIndicesFreedByTributes zones tributedSoFar
        List.distinct (emptyZones @ freedZones)

    let rec private chooseCombinations k items =
        match k, items with
        | 0, _ -> [ [] ]
        | _, [] -> []
        | k, item :: rest when k > 0 ->
            let withItem = chooseCombinations (k - 1) rest |> List.map (fun combo -> item :: combo)
            let withoutItem = chooseCombinations k rest
            withItem @ withoutItem
        | _ -> []

    let private canReachResolved (state: GameState) (card: Card) : bool =
        match card.Data.info with
        | CardInfo.Monster (_, _, _, level, _, _) ->
            let tributeCount = tributeCountForLevel level
            let zones = getActiveZones state
            let fieldMonsters = BoardQueries.monstersInZone zones

            if fieldMonsters.Length < tributeCount then
                false
            elif tributeCount = 0 then
                eligibleDestinationZones state [] |> List.isEmpty |> not
            elif tributeCount = 1 then
                fieldMonsters
                |> List.map (snd >> fun fieldMonster -> fieldMonster.Card.id)
                |> List.exists (fun tributeId ->
                    eligibleDestinationZones state [ tributeId ] |> List.isEmpty |> not)
            else
                let tributeIds =
                    fieldMonsters |> List.map (snd >> fun fieldMonster -> fieldMonster.Card.id)

                chooseCombinations 2 tributeIds
                |> List.exists (fun pair ->
                    eligibleDestinationZones state pair |> List.isEmpty |> not)
        | _ -> false

    let private isEligibleHandMonster (state: GameState) (card: Card) : bool =
        match card.Data.info, BoardQueries.findCardLocation (DuelStateAccess.boardOfGameState state) card.Data.id with
        | CardInfo.Monster _, Some (BoardQueries.InHand player) when player = state.AnsweringPlayer -> true
        | _ -> false

    let private canDeclare (state: GameState) (card: Card) : bool =
        BoardQueries.canNormalSummonOrSet state.AnsweringPlayer (DuelStateAccess.boardOfGameState state)
        && isEligibleHandMonster state card
        && canReachResolved state card

    let private eventsForSummonOrSet
        (card: Card)
        (player: PlayerId)
        (finalEvent: ChainFinalEvent)
        (tributedCardIds: CardId list)
        (zoneIndex: int)
        : Events =
        let tributeEvents = tributedCardIds |> List.map Tributed
        let zone = FieldZone.MonsterZone zoneIndex

        let finalEvents =
            match finalEvent with
            | SummonToZone -> [ Summoned (card.Data.id, zone, player) ]
            | SetToZone -> [ Event.Set (card.Data.id, zone, player) ]

        tributeEvents @ finalEvents

    let private resolveDestinationZones
        (card: Card)
        (player: PlayerId)
        (finalEvent: ChainFinalEvent)
        (tributedCardIds: CardId list)
        (zoneIndices: int list)
        (noEmptyError: GameError)
        : Result<ActionResolution, GameError> =
        ZoneSelection.awaitEmptyZones
            zoneIndices
            noEmptyError
            Target.MonsterZone
            (eventsForSummonOrSet card player finalEvent tributedCardIds)

    let rec private buildTributeContinueWith
        (state: GameState)
        (card: Card)
        (finalEvent: ChainFinalEvent)
        (requiredTributes: int)
        (tributedSoFar: CardId list)
        (starter: GameAction)
        : GameAction -> Result<ActionResolution, GameError> =
        fun action ->
            match action with
            | SelectTarget (Target.Card cardId) ->
                let eligibleTributes =
                    eligibleTributeTargets state
                    |> List.filter (fun id -> not (List.contains id tributedSoFar))

                if not (List.contains cardId eligibleTributes) then
                    Error (InvalidSelectTarget (Target.Card cardId))
                else
                    let tributedAfterStep = tributedSoFar @ [ cardId ]
                    let remainingTributes = requiredTributes - tributedAfterStep.Length

                    if remainingTributes > 0 then
                        let nextTributeChoices =
                            eligibleTributeTargets state
                            |> List.filter (fun id -> not (List.contains id tributedAfterStep))
                            |> List.map (fun id -> SelectTarget (Target.Card id))

                        Ok (
                            ActionResolution.AwaitingInput (
                                nextTributeChoices,
                                buildTributeContinueWith state card finalEvent requiredTributes tributedAfterStep starter
                            )
                        )
                    else
                        let zoneIndices = eligibleDestinationZones state tributedAfterStep

                        resolveDestinationZones
                            card
                            state.AnsweringPlayer
                            finalEvent
                            tributedAfterStep
                            zoneIndices
                            (ActionNotAvailable starter)
            | other -> Error (ActionNotAvailable other)

    let private startChain
        (state: GameState)
        (card: Card)
        (finalEvent: ChainFinalEvent)
        (starter: GameAction)
        : Result<ActionResolution, GameError> =
        if not (BoardQueries.canNormalSummonOrSet state.AnsweringPlayer (DuelStateAccess.boardOfGameState state)) then
            Error NormalSummonAlreadyUsed
        elif not (isEligibleHandMonster state card) then
            Error (NotAMonster card.Data.id)
        elif not (canReachResolved state card) then
            Error (ActionNotAvailable starter)
        else
            match card.Data.info with
            | CardInfo.Monster (_, _, _, level, _, _) ->
                let requiredTributes = tributeCountForLevel level

                if requiredTributes = 0 then
                    let zoneIndices = eligibleDestinationZones state []

                    resolveDestinationZones
                        card
                        state.AnsweringPlayer
                        finalEvent
                        []
                        zoneIndices
                        (ActionNotAvailable starter)
                else
                    let tributeChoices =
                        eligibleTributeTargets state |> List.map (fun id -> SelectTarget (Target.Card id))

                    Ok (
                        ActionResolution.AwaitingInput (
                            tributeChoices,
                            buildTributeContinueWith state card finalEvent requiredTributes [] starter
                        )
                    )
            | _ -> Error (NotAMonster card.Data.id)

    let declareNormalSummon (state: GameState) (card: Card) : Result<ActionResolution, GameError> =
        startChain state card SummonToZone (NormalSummon card.Data.id)

    let declareNormalSet (state: GameState) (card: Card) : Result<ActionResolution, GameError> =
        startChain state card SetToZone (GameAction.Set card.Data.id)

    let private specialSummonPositionChoices =
        [ SelectSummonPosition FaceUpAttack; SelectSummonPosition FaceUpDefense ]

    let private buildSpecialSummonPositionContinueWith
        (state: GameState)
        (card: Card)
        (tributedCardId: CardId)
        : GameAction -> Result<ActionResolution, GameError> =
        fun action ->
            match action with
            | SelectSummonPosition position when position = FaceUpAttack || position = FaceUpDefense ->
                let zoneIndices = eligibleDestinationZones state [ tributedCardId ]
                let player = state.AnsweringPlayer

                ZoneSelection.awaitEmptyZones
                    zoneIndices
                    (ActionNotAvailable (SpecialSummon card.Data.id))
                    Target.MonsterZone
                    (fun zoneIndex -> [
                        Tributed tributedCardId
                        SpecialSummoned (card.Data.id, FieldZone.MonsterZone zoneIndex, player, position)
                    ])
            | SelectSummonPosition _ -> Error (ActionNotAvailable action)
            | other -> Error (ActionNotAvailable other)

    let private buildSpecialSummonTributeContinueWith
        (state: GameState)
        (card: Card)
        (eligibleTributeIds: CardId list)
        : GameAction -> Result<ActionResolution, GameError> =
        fun action ->
            match action with
            | SelectTarget (Target.Card cardId) when List.contains cardId eligibleTributeIds ->
                Ok (
                    ActionResolution.AwaitingInput (
                        specialSummonPositionChoices,
                        buildSpecialSummonPositionContinueWith state card cardId
                    )
                )
            | SelectTarget (Target.Card cardId) -> Error (InvalidSelectTarget (Target.Card cardId))
            | other -> Error (ActionNotAvailable other)

    let declareSpecialSummon (state: GameState) (card: Card) : Result<ActionResolution, GameError> =
        let board = CardDataProjection.ofGameStateBoardFields state

        if not (card.Effects.canSpecialSummon board) then
            Error (ActionNotAvailable (SpecialSummon card.Data.id))
        elif not (isEligibleHandMonster state card) then
            Error (NotAMonster card.Data.id)
        else
            let eligibleTributes =
                card.Effects.specialSummonTributes board
                |> List.map (fun fieldMonster -> fieldMonster.Card.id)
                |> List.filter (fun tributeId ->
                    eligibleDestinationZones state [ tributeId ] |> List.isEmpty |> not)

            if List.isEmpty eligibleTributes then
                Error (ActionNotAvailable (SpecialSummon card.Data.id))
            else
                let tributeChoices = eligibleTributes |> List.map (fun id -> SelectTarget (Target.Card id))

                Ok (
                    ActionResolution.AwaitingInput (
                        tributeChoices,
                        buildSpecialSummonTributeContinueWith state card eligibleTributes
                    )
                )
