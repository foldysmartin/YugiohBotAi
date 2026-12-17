namespace YugiohBot.MctsPlayer

open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.PlayerView
open YugiohBot.ValueObjects

/// Search over sampled worlds for one decision.
module internal MctsSearch =

    /// Plies (one Duel.apply each) searched from the root before the leaf is scored.
    let private plyCap = 60

    let private leafReward (rootSeat: PlayerId) (leaf: DuelState) : float =
        MctsPlayerInternal.evaluate rootSeat (PlayerView.project rootSeat leaf)

    /// Uniform random play until the duel ends, no action is listed, or the ply cap is reached.
    let rec private playout (rng: System.Random) (depth: int) (state: DuelState) : Result<DuelState, DuelError> =
        if depth >= plyCap || state.Board.GameOver.IsSome then
            Ok state
        else
            match Duel.actions state with
            | [] -> Ok state
            | listed ->
                Duel.apply state (List.item (rng.Next listed.Length) listed)
                |> Result.bind (playout rng (depth + 1))

    let private meanReward rng rootSeat world playouts action =
        List.replicate playouts action
        |> List.fold
            (fun total action ->
                total
                |> Result.bind (fun sum ->
                    Duel.apply world action
                    |> Result.bind (playout rng 1)
                    |> Result.map (fun leaf -> sum + leafReward rootSeat leaf)))
            (Ok 0.0)
        |> Result.map (fun sum -> sum / float playouts)

    /// Mean playout reward of each root action in one world; None when the world is discarded.
    let private flatSearchWorld rng rootSeat world (legal: Action list) iterations : float list option =
        let playouts = max 1 (iterations / legal.Length)

        legal
        |> List.fold
            (fun means action ->
                means
                |> Result.bind (fun means ->
                    meanReward rng rootSeat world playouts action |> Result.map (fun mean -> mean :: means)))
            (Ok [])
        |> Result.map List.rev
        |> Result.toOption

    let private searchWorld config state seat decisionSeed legal worldIndex =
        let rng = System.Random(MctsWorld.worldSeed decisionSeed worldIndex)
        let world = MctsWorld.sampleWorld rng seat state
        flatSearchWorld rng seat world legal (Positive.value config.IterationsPerDecision)

    /// The legal action with the best summed mean reward across surviving worlds; ties go to the
    /// earliest legal action, and the first legal action is returned when every world is discarded.
    let decide
        (config: SimulationConfig)
        (state: DuelState)
        (seat: PlayerId)
        (decisionIndex: int)
        (legal: Action list)
        : Action =
        match legal with
        | [ only ] -> only
        | _ ->
            let decisionSeed = MctsWorld.decisionSeed config decisionIndex

            let surviving =
                [ 0 .. Positive.value config.WorldsPerDecision - 1 ]
                |> List.choose (searchWorld config state seat decisionSeed legal)

            match surviving with
            | [] -> List.head legal
            | first :: rest ->
                let totals = rest |> List.fold (List.map2 (+)) first
                let best = List.max totals
                List.item (List.findIndex ((=) best) totals) legal
