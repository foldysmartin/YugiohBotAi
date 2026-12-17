namespace YugiohBot.MctsPlayer

open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.PlayerView
open YugiohBot.Shuffle

/// Seeds and determinisation: the random streams of a decision and the worlds it searches.
module internal MctsWorld =

    // SplitMix64 (Steele, Lea and Flood 2014): the golden-ratio increment and the two finaliser
    // multipliers. Fixed so that derived seeds agree across runs, processes and machines.
    [<Literal>]
    let private GoldenGamma = 0x9E3779B97F4A7C15UL

    [<Literal>]
    let private FirstMultiplier = 0xBF58476D1CE4E5B9UL

    [<Literal>]
    let private SecondMultiplier = 0x94D049BB133111EBUL

    let private finalize (z: uint64) : uint64 =
        let z = (z ^^^ (z >>> 30)) * FirstMultiplier
        let z = (z ^^^ (z >>> 27)) * SecondMultiplier
        z ^^^ (z >>> 31)

    /// Derives a child seed from a parent seed and an index with 64-bit wrapping arithmetic.
    /// Never HashCode or GetHashCode: those are randomised per process.
    let mix (seed: int) (index: int) : int =
        let packed = (uint64 (uint32 seed) <<< 32) ||| uint64 (uint32 index)
        int (uint32 (finalize (packed + GoldenGamma)))

    /// The seed of one decision: decisionSeed = mix(Seed, DecisionIndex).
    let decisionSeed (config: SimulationConfig) (handle: Handle) : int =
        mix config.Seed (Handle.decisionIndex handle)

    /// The seed of one world of a decision: worldSeed = mix(decisionSeed, worldIndex).
    let worldSeed (decisionSeed: int) (worldIndex: int) : int = mix decisionSeed worldIndex

    let private visibleOpponentHandIds (seat: PlayerId) (state: DuelState) : Set<CardId> =
        (PlayerView.project seat state).OpponentZones.Hand.Visible
        |> List.map (fun card -> card.id)
        |> Set.ofList

    /// Deals the sampled cards into the hidden hand slots in order; visible cards keep their slots.
    let private refillHiddenSlots (isVisible: CardData -> bool) (hand: CardData list) (sampled: CardData list) =
        hand
        |> List.mapFold
            (fun remaining card ->
                if isVisible card then
                    card, remaining
                else
                    List.head remaining, List.tail remaining)
            sampled
        |> fst

    let private sampleOpponentZones (rng: System.Random) (isVisible: CardData -> bool) (zones: Board.PlayerZones) =
        let hidden = zones.Hand |> List.filter (isVisible >> not)
        let pool = Shuffle.shuffle rng (hidden @ zones.Deck)
        let sampledHand, sampledDeck = List.splitAt hidden.Length pool

        { zones with
            Hand = refillHiddenSlots isVisible zones.Hand sampledHand
            Deck = sampledDeck }

    let private shuffleDeck (rng: System.Random) (zones: Board.PlayerZones) =
        { zones with Deck = Shuffle.shuffle rng zones.Deck }

    /// One determinisation of the true state for the seat (belief model B): the opponent's hidden hand
    /// cards and deck are reshuffled together and dealt back, hand cards visible to the seat stay put,
    /// and the seat's own deck order is reshuffled. Everything else, ids included, is unchanged, so
    /// effect hooks and pending continuations still apply.
    let sampleWorld (rng: System.Random) (seat: PlayerId) (state: DuelState) : DuelState =
        let visibleIds = visibleOpponentHandIds seat state
        let isVisible (card: CardData) = visibleIds.Contains card.id

        let zones =
            state.Board.Zones
            |> PlayerPair.update (MctsPlayerInternal.opponentOf seat) (sampleOpponentZones rng isVisible)
            |> PlayerPair.update seat (shuffleDeck rng)

        { state with Board = { state.Board with Zones = zones } }
