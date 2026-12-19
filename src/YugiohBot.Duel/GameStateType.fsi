namespace YugiohBot.Duel


open YugiohBot.Board
/// <summary>Card behaviour hooks evaluated against a mechanical <see cref="T:YugiohBot.Board.Board.BoardState"/>.</summary>
/// <seealso cref="T:YugiohBot.Duel.Card"/>
/// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
type [<NoEquality; NoComparison>] CardEffects = {
    /// <summary>Whether this card may be normal summoned in the current board state.</summary>
    /// <returns><c>true</c> when a normal summon is legal; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
    canNormalSummon: Board.BoardState -> bool

    /// <summary>
    /// Whether this card may be set face-down in the current board state.
    /// Monsters use normal-set rules; spells and traps use spell/trap zone rules.
    /// </summary>
    /// <returns><c>true</c> when a set is legal; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
    canSet: Board.BoardState -> bool

    /// <summary>Whether this card may declare an attack in the current board state.</summary>
    /// <returns><c>true</c> when an attack declaration is legal; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
    canAttack: Board.BoardState -> bool

    /// <summary>
    /// Whether this card may be activated in the current board state.
    /// Fast-window and spell-speed gating beyond what the board represents is enforced by
    /// <see cref="M:YugiohBot.Duel.Duel.actions(YugiohBot.Duel.DuelState)"/>.
    /// </summary>
    /// <returns><c>true</c> when activation is legal on the board snapshot; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
    canActivate: Board.BoardState -> bool

    /// <summary>Whether this card may be special summoned in the current board state.</summary>
    /// <returns><c>true</c> when a special summon is legal; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
    /// <seealso cref="M:YugiohBot.Duel.Action.SpecialSummon"/>
    canSpecialSummon: Board.BoardState -> bool

    /// <summary>
    /// Field monsters that may be tributed when special summoning this card from hand.
    /// Empty when this card has no tribute-based special summon.
    /// </summary>
    /// <returns>Eligible tribute monsters for the current board state.</returns>
    /// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
    /// <seealso cref="T:YugiohBot.Board.Board.FieldMonster"/>
    /// <seealso cref="M:YugiohBot.Duel.Action.SpecialSummon"/>
    specialSummonTributes: Board.BoardState -> Board.FieldMonster list

    /// <summary>
    /// Reactive effect text for a single <see cref="T:YugiohBot.Board.Event"/>.
    /// May return <see cref="F:YugiohBot.Duel.ActionResolution.AwaitingInput"/> for player input chains.
    /// </summary>
    /// <returns><see cref="T:YugiohBot.Duel.ActionResolution"/> describing trigger outcomes.</returns>
    /// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
    /// <seealso cref="T:YugiohBot.Board.Event"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    triggerEffect: Board.BoardState -> Event -> ActionResolution

    /// <summary>
    /// Ongoing buff reconciliation pass for face-up field cards only.
    /// Must return <see cref="F:YugiohBot.Duel.ActionResolution.Resolvable"/> only;
    /// <see cref="F:YugiohBot.Duel.ActionResolution.AwaitingInput"/> is ignored during the continuous pass.
    /// Graveyard, hand, deck, and face-down cards are not invoked.
    /// </summary>
    /// <returns><see cref="T:YugiohBot.Duel.ActionResolution"/> describing continuous effect outcomes.</returns>
    /// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    continuousEffect: Board.BoardState -> ActionResolution
}

/// <summary>Card instance for construction and effect rebinding: printed data plus behaviour hooks.</summary>
/// <seealso cref="T:YugiohBot.Board.CardData"/>
/// <seealso cref="T:YugiohBot.Duel.CardEffects"/>
and [<NoEquality; NoComparison>] Card = {
    /// <summary>Identity and printed info (no behaviour).</summary>
    Data: CardData
    /// <summary>Eligibility and effect hooks over <see cref="T:YugiohBot.Board.Board.BoardState"/>.</summary>
    Effects: CardEffects
}

/// <summary>Outcome of applying a card action or resolving an effect chain.</summary>
and [<NoEquality; NoComparison>] ActionResolution =
    /// <summary>
    /// Effect body that produces events when applied to a <see cref="T:YugiohBot.Board.Board.BoardState"/>.
    /// For chain links, the engine stores <c>resolve</c> and invokes it at LIFO resolution;
    /// continuous effects still apply <c>resolve</c> immediately.
    /// </summary>
    | Resolvable of resolve: (Board.BoardState -> Events)
    /// <summary>
    /// Pause for a player choice; events that must occur before this pause are applied via
    /// <see cref="F:YugiohBot.Duel.ActionResolution.Resolvable"/> first.
    /// </summary>
    | AwaitingInput of
        choices: Action list *
        continueWith: (Action -> Result<ActionResolution, DuelError>)

/// <summary>Which side holds fast-effect priority relative to <see cref="P:YugiohBot.Board.Board.BoardState.PlayerTurn"/>.</summary>
and WindowKind =
    /// <summary>Turn player may Activate or Pass.</summary>
    | TurnPlayerFast
    /// <summary>Non-turn player may Activate or Pass.</summary>
    | OpponentFast

/// <summary>Paused resolution waiting for a follow-up <see cref="T:YugiohBot.Duel.Action"/> choice.</summary>
and [<NoEquality; NoComparison>] PendingResolution =
    /// <summary>Targeting or zone selection for an effect or summon owned by <paramref name="sourceCardId"/>.</summary>
    /// <remarks>
    /// <paramref name="continueWith"/> resolves the chosen follow-up against the state the caller
    /// supplies, not a snapshot captured when the effect paused. This lets a determinized world
    /// (sampled between pause and follow-up) survive resolution. The pause site sets
    /// <see cref="P:YugiohBot.Duel.GameState.AnsweringPlayer"/> before pausing; the continuation
    /// must not re-apply an owner override.
    /// </remarks>
    | CardInput of
        sourceCardId: CardId *
        choices: Action list *
        continueWith: (GameState -> Action -> Result<GameState, DuelError>)
    /// <summary>
    /// Fast-effect response window: legal <see cref="M:YugiohBot.Duel.Action.Activate"/> choices for
    /// the answering player plus <see cref="F:YugiohBot.Duel.Action.Pass"/>.
    /// Empty windows (no Activates) are auto-skipped. After a chain fully resolves, <paramref name="afterChain"/> runs.
    /// </summary>
    /// <remarks>
    /// <paramref name="continueWith"/> resolves the chosen <paramref name="choices"/> entry against the
    /// state the caller supplies, the same way as the <c>CardInput</c> continuation. Pass yields priority
    /// (<see cref="F:YugiohBot.Duel.WindowKind.TurnPlayerFast"/> →
    /// <see cref="F:YugiohBot.Duel.WindowKind.OpponentFast"/> → the next step of the timing window);
    /// Activate adds a chain link. <paramref name="afterChain"/> stays a separate field because the
    /// activation reads it from the still-pending window when the new link is declared, including when
    /// a trigger declares the link while the activation's events are folded.
    /// </remarks>
    | FastActionWindow of
        kind: WindowKind *
        choices: Action list *
        afterChain: (GameState -> Result<GameState, DuelError>) *
        continueWith: (GameState -> Action -> Result<GameState, DuelError>)

/// <summary>
/// Opaque stack of unresolved activations. Resolve bodies stay private to the duel engine;
/// consumers inspect activation order via <see cref="P:YugiohBot.Duel.Chain.CardIds"/>.
/// </summary>
and [<Sealed; NoEquality; NoComparison>] Chain =
    /// <summary>Whether there are no unresolved links.</summary>
    /// <returns><c>true</c> when the chain is empty; otherwise <c>false</c>.</returns>
    member IsEmpty: bool

    /// <summary>
    /// Activating <see cref="T:YugiohBot.Board.CardId"/> values in activation order;
    /// index 0 is Chain Link 1.
    /// </summary>
    /// <returns>Card ids for each unresolved link.</returns>
    /// <seealso cref="T:YugiohBot.Board.CardId"/>
    member CardIds: CardId list

    /// <summary>Number of unresolved links.</summary>
    /// <returns>Link count.</returns>
    member Length: int

    /// <summary>Empty chain with no unresolved links.</summary>
    /// <returns>An empty <see cref="T:YugiohBot.Duel.Chain"/>.</returns>
    static member Empty: Chain

    /// <summary>Internal link pairs for LIFO resolution within the duel assembly.</summary>
    member internal Links: (CardId * (Board.BoardState -> Events)) list

    /// <summary>Build a chain from internal link pairs.</summary>
    static member internal FromLinks: (CardId * (Board.BoardState -> Events)) list -> Chain

/// <summary>
/// Effect-evaluation snapshot assembled from <see cref="T:YugiohBot.Duel.DuelState"/> for engine pipelines.
/// Not returned by <see cref="M:YugiohBot.Duel.Duel.createGame(System.Random,YugiohBot.Board.PlayerId,YugiohBot.Duel.Card list,YugiohBot.Duel.Card list)"/>.
/// </summary>
/// <remarks>
/// Zone occupants are <see cref="T:YugiohBot.Board.CardData"/> only. Behaviour hooks live in
/// <see cref="P:YugiohBot.Duel.GameState.Effects"/>. Card hooks receive a projected
/// <see cref="T:YugiohBot.Board.Board.BoardState"/>.
/// </remarks>
and [<NoEquality; NoComparison>] GameState = {
    PlayerTurn: PlayerId
    /// <summary>Player who may act on chained or pending choices.</summary>
    AnsweringPlayer: PlayerId
    TurnNumber: int
    Phase: Phase
    Zones: PlayerPair<Board.PlayerZones>
    LifePoints: PlayerPair<int>
    GameOver: (PlayerId * GameEndReason) option
    PendingResolution: PendingResolution option
    /// <summary>
    /// Unresolved chain links in activation order; index 0 is Chain Link 1.
    /// Empty when no activations are pending resolution.
    /// Ids follow <see cref="P:YugiohBot.Board.Board.BoardState.Chain"/> after successful board applies.
    /// </summary>
    /// <seealso cref="T:YugiohBot.Duel.Chain"/>
    Chain: Chain
    /// <summary>
    /// Extra visibility entries (private looks and public reveals). Empty when none.
    /// </summary>
    /// <seealso cref="T:YugiohBot.Board.Board.AdditionalVisibility"/>
    AdditionalVisibility: Board.AdditionalVisibility list
    /// <summary>Effect hooks keyed by <see cref="T:YugiohBot.Board.CardId"/>.</summary>
    /// <seealso cref="T:YugiohBot.Duel.CardEffects"/>
    Effects: Map<CardId, CardEffects>
}
