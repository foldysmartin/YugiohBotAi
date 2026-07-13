namespace YugiohBot.CardEffects

module internal MonsterDraftBuffImpl =

    open YugiohBot.Duel

    let private fieldMonsterFromEvent (state: GameState) (event: GameEvent) =
        match event with
        | Summoned (monsterId, _) | Set (monsterId, _) | FlipSummoned monsterId | Flipped monsterId ->
            GameQueries.findFieldMonsterByCardId state monsterId
            |> Option.map (fun (_, _, fieldMonster) -> fieldMonster)
        | _ -> None

    let private syntheticFieldMonster (card: Card) = {
        Card = card
        Position = FaceUpAttack
        SummonedOnTurn = 0
        PositionChangedOnTurn = None
        AttackedOnTurn = None
        Modifications = []
    }

    let private monstersForFullScan (state: GameState) (card: Card) (eligible: Eligible) =
        let onField = BuffBehaviourCore.eligibleMonstersOnField state eligible
        let selfFieldMonster = syntheticFieldMonster card

        if eligible selfFieldMonster && not (onField |> List.exists (fun m -> m.Card.id = card.id)) then
            onField @ [ selfFieldMonster ]
        else
            onField

    let private modificationSource = function
        | AttackIncrease (_, source)
        | AttackDecrease (_, source)
        | DefenseIncrease (_, source)
        | DefenseDecrease (_, source)
        | SwapAttackAndDefense source -> source

    let private removalEventsForActiveBuffs (state: GameState) (card: Card) (eligible: Eligible) =
        BuffBehaviourCore.removalEventsForSource card.id (
            BuffBehaviourCore.eligibleMonstersOnField state eligible
            |> List.filter (fun fieldMonster ->
                fieldMonster.Modifications
                |> List.exists (fun modification -> modificationSource modification = card.id))
        )

    let private prependResolvedEvents (extraEvents: GameEvent list) (resolution: ActionResolution) =
        match resolution with
        | ActionResolution.Resolved events -> ActionResolution.Resolved (events @ extraEvents)
        | other -> other

    let private buffEventsForFullScan (state: GameState) (card: Card) (eligible: Eligible) (buff: Buff) =
        BuffBehaviourCore.modificationEventsForRule card.id eligible buff (monstersForFullScan state card eligible)

    let private removalEventsWhenActive (state: GameState) (card: Card) (eligible: Eligible) =
        removalEventsForActiveBuffs state card eligible

    let rec private wrapContinueWithForFullScan
        (state: GameState)
        (card: Card)
        (eligible: Eligible)
        (buff: Buff)
        (continueWith: GameAction -> Result<ActionResolution, GameError>)
        =
        fun action ->
            match continueWith action with
            | Ok (ActionResolution.AwaitingInput (partialEvents, choices, nextContinueWith)) ->
                Ok (
                    ActionResolution.AwaitingInput (
                        partialEvents,
                        choices,
                        wrapContinueWithForFullScan state card eligible buff nextContinueWith
                    )
                )
            | Ok (ActionResolution.Resolved events) ->
                Ok (ActionResolution.Resolved (events @ buffEventsForFullScan state card eligible buff))
            | other -> other

    let private wrapEntryHookForFullScan
        (state: GameState)
        (card: Card)
        (eligible: Eligible)
        (buff: Buff)
        (hook: GameState -> Result<ActionResolution, GameError>)
        =
        match hook state with
        | Ok (ActionResolution.AwaitingInput (partialEvents, choices, continueWith)) ->
            Ok (
                ActionResolution.AwaitingInput (
                    partialEvents,
                    choices,
                    wrapContinueWithForFullScan state card eligible buff continueWith
                )
            )
        | Ok (ActionResolution.Resolved events) ->
            Ok (ActionResolution.Resolved (events @ buffEventsForFullScan state card eligible buff))
        | other -> other

    let monsterBuffLayer (eligible: Eligible) (buff: Buff) (card: Card) : Card =
        { card with
            normalSummon =
                fun state -> wrapEntryHookForFullScan state card eligible buff card.normalSummon
            flipSummon =
                fun state -> wrapEntryHookForFullScan state card eligible buff card.flipSummon
            resolveFlip =
                fun state ->
                    if GameQueries.isMainPhase state then
                        card.resolveFlip state
                    else
                        wrapEntryHookForFullScan state card eligible buff card.resolveFlip
            onDestroyed =
                fun state ->
                    card.onDestroyed state
                    |> prependResolvedEvents (removalEventsWhenActive state card eligible)
            onTributed =
                fun state ->
                    card.onTributed state
                    |> prependResolvedEvents (removalEventsWhenActive state card eligible)
            continuousEffect =
                fun state event ->
                    match fieldMonsterFromEvent state event with
                    | Some fieldMonster when fieldMonster.Card.id <> card.id && eligible fieldMonster ->
                        let buffEvents =
                            BuffBehaviourCore.modificationEventsForRule card.id eligible buff [ fieldMonster ]

                        card.continuousEffect state event |> prependResolvedEvents buffEvents
                    | _ -> card.continuousEffect state event }
