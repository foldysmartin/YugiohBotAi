namespace YugiohBot.MctsPlayer

open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.PlayerView
open YugiohBot.ValueObjects

/// Search over sampled worlds for one decision.
module internal MctsSearch =

    /// Plies (one Duel.apply each) searched from the root before the leaf is scored.
    [<Literal>]
    let private PlyCap = 60

    /// The root seat's score of a leaf, from its own redacted view.
    let private leafReward (rootSeat: PlayerId) (leaf: DuelState) : float =
        MctsPlayerInternal.evaluate rootSeat (PlayerView.project rootSeat leaf)

    let private isPastSearchHorizon (depth: int) (state: DuelState) : bool =
        depth >= PlyCap || state.Board.GameOver.IsSome

    /// Uniform random play until the duel ends, the ply cap is reached, or no action is listed.
    let rec private playout (rng: System.Random) (depth: int) (state: DuelState) : Result<DuelState, DuelError> =
        let listed = if isPastSearchHorizon depth state then [] else Duel.actions state

        match listed with
        | [] -> Ok state
        | _ ->
            Duel.apply state (List.item (rng.Next listed.Length) listed)
            |> Result.bind (playout rng (depth + 1))

    /// UCB1 exploration constant.
    [<Literal>]
    let private Exploration = 1.41

    /// One position in a world's search tree.
    type private Node = {
        State: DuelState
        /// The player choosing among this node's children.
        Answering: PlayerId
        /// Actions not expanded yet, in legal order; they become children one per iteration.
        Unexpanded: Action list
        /// Expanded children, in legal order.
        Children: Node list
        Visits: int
        /// Summed reward from the perspective of the player whose move led into this node.
        TotalReward: float
    }

    let private newNode (state: DuelState) (actions: Action list) : Node =
        { State = state
          Answering = Duel.answeringPlayer state
          Unexpanded = actions
          Children = []
          Visits = 0
          TotalReward = 0.0 }

    /// The world's random stream and the player the search is for.
    type private WorldSearch = { Rng: System.Random; RootSeat: PlayerId }

    /// The root seat's leaf reward seen by the given player (negamax: the duel is zero-sum, so the
    /// other player's reward is the negation).
    let private rewardFor (search: WorldSearch) (player: PlayerId) (reward: float) : float =
        if player = search.RootSeat then reward else -reward

    /// Backpropagation step: counts one visit and adds the reward as seen by the node's mover.
    let private record (search: WorldSearch) (mover: PlayerId) (reward: float) (node: Node) : Node =
        { node with
            Visits = node.Visits + 1
            TotalReward = node.TotalReward + rewardFor search mover reward }

    let private ucb (parentVisits: int) (child: Node) : float =
        child.TotalReward / float child.Visits
        + Exploration * sqrt (log (float parentVisits) / float child.Visits)

    /// The index of the largest value; ties go to the earliest, which is the earliest legal action.
    let private firstIndexOfMax (values: 'T list) : int =
        List.findIndex ((=) (List.max values)) values

    /// Selection: the index of the child with the highest UCB1 score.
    let private selectChild (node: Node) : int =
        node.Children |> List.map (ucb node.Visits) |> firstIndexOfMax

    let private isLeaf (depth: int) (node: Node) : bool =
        isPastSearchHorizon depth node.State
        || (List.isEmpty node.Unexpanded && List.isEmpty node.Children)

    /// Expansion and playout: applies the next unexpanded action, plays out randomly from the child,
    /// and returns the child already holding its first visit.
    let private expand (search: WorldSearch) (depth: int) (node: Node) (action: Action) =
        Duel.apply node.State action
        |> Result.bind (fun childState ->
            playout search.Rng (depth + 1) childState
            |> Result.map (fun leaf ->
                let reward = leafReward search.RootSeat leaf
                let child = newNode childState (Duel.actions childState)
                record search node.Answering reward child, reward))

    /// One MCTS iteration below the node at the given depth: grows or descends the tree, then backs
    /// the reward up into this node. Returns the updated node and the root seat's reward; mover is the
    /// player whose move led into the node.
    let rec private visit (search: WorldSearch) (mover: PlayerId) (depth: int) (node: Node) =
        let grown =
            if isLeaf depth node then
                Ok(node, leafReward search.RootSeat node.State)
            else
                match node.Unexpanded with
                | action :: remaining ->
                    expand search depth node action
                    |> Result.map (fun (child, reward) ->
                        { node with Unexpanded = remaining; Children = node.Children @ [ child ] }, reward)
                | [] -> visitBestChild search depth node

        grown |> Result.map (fun (updated, reward) -> record search mover reward updated, reward)

    /// Selection step: continues the iteration in the child UCB1 prefers.
    and private visitBestChild (search: WorldSearch) (depth: int) (node: Node) =
        let index = selectChild node

        visit search node.Answering (depth + 1) (List.item index node.Children)
        |> Result.map (fun (child, reward) -> { node with Children = List.updateAt index child node.Children }, reward)

    let rec private iterate (search: WorldSearch) (remaining: int) (root: Node) : Result<Node, DuelError> =
        if remaining = 0 then
            Ok root
        else
            match visit search search.RootSeat 0 root with
            | Ok(updated, _) -> iterate search (remaining - 1) updated
            | Error error -> Error error

    /// Root-child visit counts in legal order, unexpanded actions counting zero.
    let private rootVisits (root: Node) : int list =
        (root.Children |> List.map (fun child -> child.Visits))
        @ (root.Unexpanded |> List.map (fun _ -> 0))

    /// Runs the world's MCTS from the given root actions; None when Duel.apply fails in the world.
    let private searchTree (search: WorldSearch) (world: DuelState) (legal: Action list) (iterations: int) =
        newNode world legal
        |> iterate search iterations
        |> Result.map rootVisits
        |> Result.toOption

    /// Samples one world with its own random stream and searches it; the world owns its RNG and tree,
    /// so worlds can run in parallel.
    let private searchWorld
        (config: SimulationConfig)
        (state: DuelState)
        (seat: PlayerId)
        (decisionSeed: int)
        (legal: Action list)
        (worldIndex: int)
        =
        let rng = System.Random(MctsWorld.worldSeed decisionSeed worldIndex)
        let world = MctsWorld.sampleWorld rng seat state
        searchTree { Rng = rng; RootSeat = seat } world legal (Positive.value config.IterationsPerDecision)

    /// Sums the surviving worlds' visit counts per legal index, in world-index order, so the total
    /// does not depend on which world finished first. None when every world was discarded.
    let private mergeVisits (worlds: int list option array) : int list option =
        match worlds |> Array.choose id |> Array.toList with
        | [] -> None
        | first :: rest -> Some(List.fold (List.map2 (+)) first rest)

    /// The legal action with the most root visits summed across surviving worlds; ties go to the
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

            [| 0 .. Positive.value config.WorldsPerDecision - 1 |]
            |> Array.Parallel.map (searchWorld config state seat decisionSeed legal)
            |> mergeVisits
            |> Option.map (fun totals -> List.item (firstIndexOfMax totals) legal)
            |> Option.defaultWith (fun () -> List.head legal)
