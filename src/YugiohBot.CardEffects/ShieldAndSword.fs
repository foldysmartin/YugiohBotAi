namespace YugiohBot.CardEffects

module internal ShieldAndSword =

    open YugiohBot.Duel

    let private modificationSource = function
        | AttackIncrease (_, source)
        | AttackDecrease (_, source)
        | DefenseIncrease (_, source)
        | DefenseDecrease (_, source)
        | SwapAttackAndDefense source -> source

    let private faceUpMonstersOnField (state: GameState) =
        state.Zones
        |> Map.toList
        |> List.collect (fun (_, zones) ->
            zones.MonsterZones
            |> List.choose id
            |> List.filter FiltersImpl.faceUp)

    let private activate (state: GameState) (card: Card) : Result<ActionResolution, GameError> =
        let swapEvents =
            faceUpMonstersOnField state
            |> List.map (fun fieldMonster ->
                ModificationApplied (fieldMonster.Card.id, SwapAttackAndDefense card.id))

        Ok (
            ActionResolution.Resolved (
                Activated card.id :: swapEvents @ [ SentToGraveyard card.id ]
            )
        )

    let private continuousEffect (state: GameState) (event: GameEvent) (card: Card) =
        match event with
        | TurnEnded ->
            let removalEvents =
                state.Zones
                |> Map.toList
                |> List.collect (fun (_, zones) ->
                    zones.MonsterZones
                    |> List.choose id
                    |> List.choose (fun fieldMonster ->
                        if
                            fieldMonster.Modifications
                            |> List.exists (fun modification -> modificationSource modification = card.id)
                        then
                            Some (ModificationRemoved (fieldMonster.Card.id, card.id))
                        else
                            None))

            ActionResolution.Resolved removalEvents
        | _ -> ActionResolution.Resolved []

    let shieldAndSwordCard () : Card =
        SpellCards.normalSpellCard
            "Shield & Sword"
            activate
            SpellCards.defaultDestroy
            continuousEffect
