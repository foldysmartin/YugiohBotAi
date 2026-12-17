namespace YugiohBot.Board

open YugiohBot.ValueObjects

module Board =
    /// <summary>
    /// Extra card visibility outside normal public-zone rules.
    /// Private looks and public reveals share this list; snapshots use <see cref="T:YugiohBot.Board.CardData"/>.
    /// </summary>
    /// <seealso cref="T:YugiohBot.Board.VisibilityScope"/>
    /// <seealso cref="T:YugiohBot.Board.CardData"/>
    /// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
    type AdditionalVisibility = {
        /// <summary>Snapshot of the card that is additionally visible.</summary>
        card: CardData
        /// <summary>Whether the snapshot is private to one player or public to all.</summary>
        scope: VisibilityScope
    }

    /// <summary>Spell or trap occupying a spell/trap or field zone (<see cref="T:YugiohBot.Board.CardData"/> only).</summary>
    type FieldSpellTrap = {
        Card: CardData
        Position: SpellTrapPosition
        /// <summary>Turn number when this card was set face-down, if applicable.</summary>
        SetOnTurn: int option
        EquippedTo: CardId option
        /// <summary>
        /// Global duel turn number when this card was activated face-up.
        /// <c>None</c> while face-down or never activated.
        /// </summary>
        ActivatedOnTurn: int option
    }

    /// <summary>Monster occupying a monster zone with battle metadata (<see cref="T:YugiohBot.Board.CardData"/> only).</summary>
    type FieldMonster = {
        Card: CardData
        Position: Position
        SummonedOnTurn: int
        PositionChangedOnTurn: int option
        AttackedOnTurn: int option
        Modifications: Modification list
    }

    /// <summary>All zones owned by one duelist (<see cref="T:YugiohBot.Board.CardData"/> lists and field occupants).</summary>
    type PlayerZones = {
        Deck: CardData list
        Hand: CardData list
        MonsterZones: ZoneRow<FieldMonster>
        SpellTrapZones: ZoneRow<FieldSpellTrap>
        FieldZone: FieldSpellTrap option
        Graveyard: CardData list
        NormalSummonOnTurn: Positive<int> option
    }

    /// <summary>Pure board snapshot: zones, LP, phase, turn, chain ids, and extra visibility.</summary>
    /// <remarks>
    /// Nested under <see cref="T:YugiohBot.Board.Board"/> so duel <c>GameState</c> record updates stay unambiguous
    /// while Card-bearing zones remain on the duel side. Does not hold active-player windows, pending input,
    /// effect hooks, or event history. Mutate only via
    /// <see cref="M:YugiohBot.Board.Board.apply(YugiohBot.Board.Board.BoardState,YugiohBot.Board.Events)"/>.
    /// </remarks>
    /// <seealso cref="T:YugiohBot.Board.Board.PlayerZones"/>
    /// <seealso cref="T:YugiohBot.Board.Event"/>
    /// <seealso cref="T:YugiohBot.Board.BoardError"/>
    type BoardState = {
        PlayerTurn: PlayerId
        TurnNumber: Positive<int>
        Phase: Phase
        Zones: PlayerPair<PlayerZones>
        LifePoints: PlayerPair<int>
        GameOver: (PlayerId * GameEndReason) option
        /// <summary>Unresolved activation card ids in link order; index 0 is Chain Link 1.</summary>
        Chain: CardId list
        /// <summary>Extra visibility entries (private looks and public reveals). Empty when none.</summary>
        AdditionalVisibility: AdditionalVisibility list
    }

    /// <summary>
    /// Builds a <see cref="T:YugiohBot.Board.Board.BoardState"/> with empty chain, no game-over, and no additional visibility.
    /// </summary>
    /// <param name="firstPlayer">Player whose turn it is.</param>
    /// <param name="turnNumber">Current turn number.</param>
    /// <param name="phase">Current phase.</param>
    /// <param name="zones">Total per-player zones already populated with <see cref="T:YugiohBot.Board.CardData"/>.</param>
    /// <param name="lifePoints">Total per-player life points.</param>
    /// <returns>A board snapshot ready for apply.</returns>
    /// <remarks>Does not shuffle, deal, or run duel orchestration.</remarks>
    /// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
    /// <seealso cref="M:YugiohBot.Board.Board.apply(YugiohBot.Board.Board.BoardState,YugiohBot.Board.Events)"/>
    val create:
        firstPlayer: PlayerId ->
        turnNumber: Positive<int> ->
        phase: Phase ->
        zones: PlayerPair<PlayerZones> ->
        lifePoints: PlayerPair<int> ->
        BoardState

    /// <summary>Applies an ordered list of <see cref="T:YugiohBot.Board.Event"/> values to a board snapshot.</summary>
    /// <param name="state">Current board state.</param>
    /// <param name="events">Events to apply in order.</param>
    /// <returns>
    /// <c>Ok</c> with the updated board, or <c>Error</c> with
    /// <see cref="T:YugiohBot.Board.BoardError"/> when an event is mechanically illegal.
    /// </returns>
    /// <remarks>
    /// Pure mechanical mutation only: zones, life points, phase, turn, chain ids, visibility, and game over.
    /// Failed applies leave the prior board untouched (no partial commit for the failing event).
    /// Phase enter events set
    /// <see cref="P:YugiohBot.Board.Board.BoardState.Phase"/> only; draw and turn-advance are
    /// <see cref="F:YugiohBot.Board.Event.Drawn"/> and
    /// <see cref="F:YugiohBot.Board.Event.TurnEnded"/>. Damage enter events update nested
    /// <see cref="T:YugiohBot.Board.DamageTiming"/> on <see cref="F:YugiohBot.Board.BattleStep.Damage"/>.
    /// </remarks>
    /// <seealso cref="T:YugiohBot.Board.Event"/>
    /// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
    /// <seealso cref="T:YugiohBot.Board.BoardError"/>
    val apply: BoardState -> Events -> Result<BoardState, BoardError>

    /// <summary>Events for <paramref name="player"/> losing <paramref name="amount"/> life points.</summary>
    /// <param name="player">The duelist who loses life points.</param>
    /// <param name="amount">Life points lost; zero means nothing happens.</param>
    /// <returns>An empty list for zero, otherwise a single <see cref="F:YugiohBot.Board.Event.LifePointsLost"/>.</returns>
    /// <exception cref="T:System.InvalidOperationException">A negative amount is a caller bug.</exception>
    val lifePointsLost: player: PlayerId -> amount: int -> Events

    /// <summary>Events for <paramref name="player"/> gaining <paramref name="amount"/> life points.</summary>
    /// <param name="player">The duelist who gains life points.</param>
    /// <param name="amount">Life points gained; zero means nothing happens.</param>
    /// <returns>An empty list for zero, otherwise a single <see cref="F:YugiohBot.Board.Event.LifePointsGained"/>.</returns>
    /// <exception cref="T:System.InvalidOperationException">A negative amount is a caller bug.</exception>
    val lifePointsGained: player: PlayerId -> amount: int -> Events

    /// <summary>Events for <paramref name="player"/> drawing <paramref name="count"/> cards.</summary>
    /// <param name="player">The duelist who draws.</param>
    /// <param name="count">Cards to draw; zero means nothing happens.</param>
    /// <returns>An empty list for zero, otherwise a single <see cref="F:YugiohBot.Board.Event.Drawn"/>.</returns>
    /// <exception cref="T:System.InvalidOperationException">A negative count is a caller bug.</exception>
    val drawn: player: PlayerId -> count: int -> Events
