namespace YugiohBot.CardEffects

module internal TriggerComposition =

    open YugiohBot.Board

    open YugiohBot.Duel
    // Outer layer runs first; empty Resolvable [] falls through to the inner trigger.
    // Non-empty Resolvable bodies are not frozen — the resolve function is returned as-is
    // so chain links can read the board at LIFO resolve time.
    let wrapTrigger (outer: Board.BoardState -> Event -> ActionResolution option) (card: Card) : Card =
        let inner = card.Effects.triggerEffect

        { card with
            Effects =
                { card.Effects with
                    triggerEffect =
                        fun state event ->
                            match outer state event with
                            | Some (ActionResolution.AwaitingInput _) as awaiting -> awaiting.Value
                            | Some (ActionResolution.Resolvable resolve) ->
                                match resolve state with
                                | [] -> inner state event
                                | _ -> ActionResolution.Resolvable resolve
                            | None -> inner state event } }
