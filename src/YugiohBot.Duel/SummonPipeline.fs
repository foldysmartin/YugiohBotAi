namespace YugiohBot.Duel

module internal SummonPipeline =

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
        GameQueriesImpl.activePlayerZones state

    let private eligibleTributeTargets (state: GameState) : CardId list =
        getActiveZones state
        |> GameQueriesImpl.monstersInZone
        |> List.map (snd >> fun fieldMonster -> fieldMonster.Card.id)

    let private zoneIndicesFreedByTributes (zones: PlayerZones) (tributedCardIds: CardId list) : int list =
        GameQueriesImpl.monstersInZone zones
        |> List.choose (fun (zoneIndex, fieldMonster) ->
            if List.contains fieldMonster.Card.id tributedCardIds then
                Some zoneIndex
            else
                None)

    let private eligibleDestinationZones (state: GameState) (tributedSoFar: CardId list) : int list =
        let zones = getActiveZones state
        let emptyZones = GameQueriesImpl.emptyMonsterZoneIndices zones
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
        match card.info with
        | CardInfo.Monster (_, _, _, level, _, _) ->
            let tributeCount = tributeCountForLevel level
            let zones = getActiveZones state
            let fieldMonsters = GameQueriesImpl.monstersInZone zones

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
        match card.info, GameQueriesImpl.findCardLocation state card.id with
        | CardInfo.Monster _, InHand player when player = state.ActivePlayer -> true
        | _ -> false

    let private canDeclare (state: GameState) (card: Card) : bool =
        GameQueriesImpl.canNormalSummonOrSet state
        && isEligibleHandMonster state card
        && canReachResolved state card

    let private buildSelectZoneContinueWith
        (card: Card)
        (finalEvent: ChainFinalEvent)
        (tributedCardIds: CardId list)
        (zoneIndices: int list)
        : GameAction -> Result<ActionResolution, GameError> =
        fun action ->
            match action with
            | SelectTarget (Target.MonsterZone zoneIndex) when List.contains zoneIndex zoneIndices ->
                let tributeEvents = tributedCardIds |> List.map Tributed

                let finalEvents =
                    match finalEvent with
                    | SummonToZone -> [ Summoned (card.id, zoneIndex) ]
                    | SetToZone -> [ Set (card.id, zoneIndex) ]

                Ok (ActionResolution.Resolvable (fun _ -> tributeEvents @ finalEvents))
            | SelectTarget (Target.MonsterZone zoneIndex) -> Error (InvalidSelectTarget (Target.MonsterZone zoneIndex))
            | other -> Error (ActionNotAvailable other)

    let rec private buildTributeContinueWith
        (state: GameState)
        (card: Card)
        (finalEvent: ChainFinalEvent)
        (requiredTributes: int)
        (tributedSoFar: CardId list)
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
                                buildTributeContinueWith state card finalEvent requiredTributes tributedAfterStep
                            )
                        )
                    else
                        let zoneIndices = eligibleDestinationZones state tributedAfterStep
                        let zoneChoices = zoneIndices |> List.map (fun i -> SelectTarget (Target.MonsterZone i))

                        Ok (
                            ActionResolution.AwaitingInput (
                                zoneChoices,
                                buildSelectZoneContinueWith card finalEvent tributedAfterStep zoneIndices
                            )
                        )
            | other -> Error (ActionNotAvailable other)

    let private startChain
        (state: GameState)
        (card: Card)
        (finalEvent: ChainFinalEvent)
        (starter: GameAction)
        : Result<ActionResolution, GameError> =
        if not (GameQueriesImpl.canNormalSummonOrSet state) then
            Error NormalSummonAlreadyUsed
        elif not (isEligibleHandMonster state card) then
            Error (NotAMonster card.id)
        elif not (canReachResolved state card) then
            Error (ActionNotAvailable starter)
        else
            match card.info with
            | CardInfo.Monster (_, _, _, level, _, _) ->
                let requiredTributes = tributeCountForLevel level

                if requiredTributes = 0 then
                    let zoneIndices = eligibleDestinationZones state []
                    let zoneChoices = zoneIndices |> List.map (fun i -> SelectTarget (Target.MonsterZone i))

                    Ok (
                        ActionResolution.AwaitingInput (
                            zoneChoices,
                            buildSelectZoneContinueWith card finalEvent [] zoneIndices
                        )
                    )
                else
                    let tributeChoices =
                        eligibleTributeTargets state |> List.map (fun id -> SelectTarget (Target.Card id))

                    Ok (
                        ActionResolution.AwaitingInput (
                            tributeChoices,
                            buildTributeContinueWith state card finalEvent requiredTributes []
                        )
                    )
            | _ -> Error (NotAMonster card.id)

    let declareNormalSummon (state: GameState) (card: Card) : Result<ActionResolution, GameError> =
        startChain state card SummonToZone (NormalSummon card.id)

    let declareNormalSet (state: GameState) (card: Card) : Result<ActionResolution, GameError> =
        startChain state card SetToZone (GameAction.Set card.id)

    let private specialSummonPositionChoices =
        [ SelectSummonPosition FaceUpAttack; SelectSummonPosition FaceUpDefense ]

    let private buildSpecialSummonZoneContinueWith
        (card: Card)
        (tributedCardId: CardId)
        (position: Position)
        (zoneIndices: int list)
        : GameAction -> Result<ActionResolution, GameError> =
        fun action ->
            match action with
            | SelectTarget (Target.MonsterZone zoneIndex) when List.contains zoneIndex zoneIndices ->
                Ok (
                    ActionResolution.Resolvable (fun _ -> [
                        Tributed tributedCardId
                        SpecialSummoned (card.id, zoneIndex, position)
                    ])
                )
            | SelectTarget (Target.MonsterZone zoneIndex) -> Error (InvalidSelectTarget (Target.MonsterZone zoneIndex))
            | other -> Error (ActionNotAvailable other)

    let private buildSpecialSummonPositionContinueWith
        (state: GameState)
        (card: Card)
        (tributedCardId: CardId)
        : GameAction -> Result<ActionResolution, GameError> =
        fun action ->
            match action with
            | SelectSummonPosition position when position = FaceUpAttack || position = FaceUpDefense ->
                let zoneIndices = eligibleDestinationZones state [ tributedCardId ]
                let zoneChoices = zoneIndices |> List.map (fun i -> SelectTarget (Target.MonsterZone i))

                Ok (
                    ActionResolution.AwaitingInput (
                        zoneChoices,
                        buildSpecialSummonZoneContinueWith card tributedCardId position zoneIndices
                    )
                )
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
        if not (card.canSpecialSummon state) then
            Error (ActionNotAvailable (SpecialSummon card.id))
        elif not (isEligibleHandMonster state card) then
            Error (NotAMonster card.id)
        else
            let eligibleTributes =
                card.specialSummonTributes state
                |> List.map (fun fieldMonster -> fieldMonster.Card.id)
                |> List.filter (fun tributeId ->
                    eligibleDestinationZones state [ tributeId ] |> List.isEmpty |> not)

            if List.isEmpty eligibleTributes then
                Error (ActionNotAvailable (SpecialSummon card.id))
            else
                let tributeChoices = eligibleTributes |> List.map (fun id -> SelectTarget (Target.Card id))

                Ok (
                    ActionResolution.AwaitingInput (
                        tributeChoices,
                        buildSpecialSummonTributeContinueWith state card eligibleTributes
                    )
                )
