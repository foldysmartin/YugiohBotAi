namespace YugiohBot.Duel


open YugiohBot.Board
/// <summary>Where a card instance resides in the duel.</summary>
type CardLocation =
    | InHand of player: PlayerId
    | OnField of player: PlayerId * zone: FieldZone
    | InGraveyard of player: PlayerId
    | InDeck of player: PlayerId
    | NotFound

/// <summary>Outcome of applying a card action or resolving an effect chain.</summary>
and [<NoEquality; NoComparison>] ActionResolution =
    /// <summary>
    /// Effect body that produces events when applied to a <see cref="T:YugiohBot.Duel.GameState"/>.
    /// For chain links, the engine stores <c>resolve</c> and invokes it at LIFO resolution;
    /// continuous effects still apply <c>resolve</c> immediately.
    /// </summary>
    | Resolvable of resolve: (GameState -> Events)
    /// <summary>
    /// Pause for a player choice; events that must occur before this pause are applied via
    /// <see cref="F:YugiohBot.Duel.ActionResolution.Resolvable"/> first.
    /// </summary>
    | AwaitingInput of
        choices: GameAction list *
        continueWith: (GameAction -> Result<ActionResolution, GameError>)

/// <summary>Paused resolution waiting for a follow-up <see cref="T:YugiohBot.Duel.GameAction"/> choice.</summary>
and [<NoEquality; NoComparison>] PendingResolution =
    /// <summary>Targeting or zone selection for an effect or summon owned by <paramref name="sourceCardId"/>.</summary>
    | CardInput of
        sourceCardId: CardId *
        choices: GameAction list *
        continueWith: (GameAction -> Result<GameState, GameError>)
    /// <summary>
    /// Fast-effect response window: legal <see cref="M:YugiohBot.Duel.GameAction.Activate"/> choices for
    /// the answering player plus <see cref="F:YugiohBot.Duel.GameAction.Pass"/>.
    /// <paramref name="passStreak"/> counts consecutive Passes; <paramref name="onClose"/> runs once when the window
    /// closes (e.g. deferred phase change) and is not re-opened.
    /// </summary>
    | FastActionWindow of
        choices: GameAction list *
        passStreak: int *
        onClose: (GameState -> GameState) option

/// <summary>Card behaviour bundle: identity, printed info, eligibility, and effect hooks.</summary>
and [<NoEquality; NoComparison>] Card = {
    id: CardId
    info: CardInfo

    /// <summary>Whether this card may be normal summoned in the current state.</summary>
    /// <returns><c>true</c> when a normal summon is legal; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    canNormalSummon: GameState -> bool

    /// <summary>
    /// Whether this card may be set face-down in the current state.
    /// Monsters use normal-set rules; spells and traps use spell/trap zone rules.
    /// </summary>
    /// <returns><c>true</c> when a set is legal; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    canSet: GameState -> bool

    /// <summary>Whether this card may declare an attack in the current state.</summary>
    /// <returns><c>true</c> when an attack declaration is legal; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    canAttack: GameState -> bool

    /// <summary>
    /// Whether this card may be activated in the current state.
    /// Spells and traps both use this hook; traps additionally enforce set-turn lock, never-from-hand,
    /// and spell-speed / Battle Phase window rules inside their card-effects implementation.
    /// </summary>
    /// <returns><c>true</c> when activation is legal; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="F:YugiohBot.Duel.PendingResolution.FastActionWindow"/>
    canActivate: GameState -> bool

    /// <summary>Whether this card may be special summoned in the current state.</summary>
    /// <returns><c>true</c> when a special summon is legal; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="M:YugiohBot.Duel.GameAction.SpecialSummon"/>
    canSpecialSummon: GameState -> bool

    /// <summary>
    /// Field monsters that may be tributed when special summoning this card from hand.
    /// Empty when this card has no tribute-based special summon.
    /// </summary>
    /// <returns>Eligible tribute monsters for the current state.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Duel.FieldMonster"/>
    /// <seealso cref="M:YugiohBot.Duel.GameAction.SpecialSummon"/>
    specialSummonTributes: GameState -> FieldMonster list

    /// <summary>
    /// Reactive effect text for a single <see cref="T:YugiohBot.Board.Event"/>.
    /// May return <see cref="F:YugiohBot.Duel.ActionResolution.AwaitingInput"/> for player input chains.
    /// </summary>
    /// <returns><see cref="T:YugiohBot.Duel.ActionResolution"/> describing trigger outcomes.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Board.Event"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    triggerEffect: GameState -> Event -> ActionResolution

    /// <summary>
    /// Ongoing buff reconciliation pass.
    /// Must return <see cref="F:YugiohBot.Duel.ActionResolution.Resolvable"/> only;
    /// <see cref="F:YugiohBot.Duel.ActionResolution.AwaitingInput"/> is ignored during the continuous pass.
    /// </summary>
    /// <returns><see cref="T:YugiohBot.Duel.ActionResolution"/> describing continuous effect outcomes.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    continuousEffect: GameState -> ActionResolution
}

/// <summary>
/// Extra card visibility outside normal public-zone rules.
/// Private looks (Big Eye) and public reveals share this list.
/// Snapshots still hold full <see cref="T:YugiohBot.Duel.Card"/> bundles while duel zones remain card-bearing.
/// </summary>
/// <seealso cref="T:YugiohBot.Board.VisibilityScope"/>
/// <seealso cref="T:YugiohBot.Duel.Card"/>
/// <seealso cref="T:YugiohBot.Duel.GameState"/>
and [<NoEquality; NoComparison>] AdditionalVisibility = {
    /// <summary>Snapshot of the card that is additionally visible.</summary>
    card: Card
    /// <summary>Whether the snapshot is private to one player or public to all.</summary>
    scope: VisibilityScope
}

/// <summary>Spell or trap occupying a spell/trap or field zone.</summary>
and [<NoEquality; NoComparison>] FieldSpellTrap = {
    Card: Card
    Position: SpellTrapPosition
    /// <summary>Turn number when this card was set face-down, if applicable.</summary>
    SetOnTurn: int option
    EquippedTo: CardId option
    /// <summary>
    /// Global duel turn number when this card was activated face-up.
    /// <c>None</c> while face-down or never activated.
    /// </summary>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    ActivatedOnTurn: int option
}

/// <summary>Monster occupying a monster zone with battle metadata.</summary>
and [<NoEquality; NoComparison>] FieldMonster = {
    Card: Card
    Position: Position
    SummonedOnTurn: int
    PositionChangedOnTurn: int option
    AttackedOnTurn: int option
    Modifications: Modification list
}

/// <summary>All zones owned by one duelist.</summary>
and [<NoEquality; NoComparison>] PlayerZones = {
    Deck: Card list
    Hand: Card list
    MonsterZones: FieldMonster option list
    SpellTrapZones: FieldSpellTrap option list
    FieldZone: FieldSpellTrap option
    Graveyard: Card list
    NormalSummonOnTurn: int option
}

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
    member internal Links: (CardId * (GameState -> Events)) list

    /// <summary>Build a chain from internal link pairs.</summary>
    static member internal FromLinks: (CardId * (GameState -> Events)) list -> Chain

/// <summary>
/// Effect-evaluation snapshot assembled from <see cref="T:YugiohBot.Duel.DuelState"/> for card hooks.
/// Not returned by <see cref="M:YugiohBot.Duel.Duel.createGame(System.Random,YugiohBot.Board.PlayerId,YugiohBot.Duel.Card list,YugiohBot.Duel.Card list)"/>.
/// </summary>
/// <remarks>
/// Carries card-bearing zones plus pending resolution and open-chain context while effects still
/// operate on full <see cref="T:YugiohBot.Duel.Card"/> bundles.
/// </remarks>
and [<NoEquality; NoComparison>] GameState = {
    PlayerTurn: PlayerId
    /// <summary>Player who may act on chained or pending choices.</summary>
    AnsweringPlayer: PlayerId
    TurnNumber: int
    Phase: Phase
    Zones: Map<PlayerId, PlayerZones>
    LifePoints: Map<PlayerId, int>
    GameOver: (PlayerId * GameEndReason) option
    PendingResolution: PendingResolution option
    /// <summary>
    /// Unresolved chain links in activation order; index 0 is Chain Link 1.
    /// Empty when no activations are pending resolution.
    /// </summary>
    /// <seealso cref="T:YugiohBot.Duel.Chain"/>
    Chain: Chain
    /// <summary>
    /// Extra visibility entries (private looks and public reveals). Empty when none.
    /// </summary>
    /// <seealso cref="T:YugiohBot.Duel.AdditionalVisibility"/>
    AdditionalVisibility: AdditionalVisibility list
}
