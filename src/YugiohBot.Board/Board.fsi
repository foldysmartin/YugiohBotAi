namespace YugiohBot.Board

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
        MonsterZones: FieldMonster option list
        SpellTrapZones: FieldSpellTrap option list
        FieldZone: FieldSpellTrap option
        Graveyard: CardData list
        NormalSummonOnTurn: int option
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
    /// <seealso cref="T:YugiohBot.Board.Board.BoardError"/>
    type BoardState = {
        PlayerTurn: PlayerId
        TurnNumber: int
        Phase: Phase
        Zones: Map<PlayerId, PlayerZones>
        LifePoints: Map<PlayerId, int>
        GameOver: (PlayerId * GameEndReason) option
        /// <summary>Unresolved activation card ids in link order; index 0 is Chain Link 1.</summary>
        Chain: CardId list
        /// <summary>Extra visibility entries (private looks and public reveals). Empty when none.</summary>
        AdditionalVisibility: AdditionalVisibility list
    }

    /// <summary>
    /// Mechanical failure applying an <see cref="T:YugiohBot.Board.Event"/> to a
    /// <see cref="T:YugiohBot.Board.Board.BoardState"/>.
    /// </summary>
    /// <remarks>
    /// Returned by <see cref="M:YugiohBot.Board.Board.apply(YugiohBot.Board.Board.BoardState,YugiohBot.Board.Events)"/>
    /// instead of silently leaving the board unchanged. Surfaced to duel consumers as
    /// <c>DuelError.BoardApply</c>.
    /// </remarks>
    /// <seealso cref="M:YugiohBot.Board.Board.apply(YugiohBot.Board.Board.BoardState,YugiohBot.Board.Events)"/>
    type BoardError =
        /// <summary>The named card is not in the given player's hand.</summary>
        | CardNotInHand of cardId: CardId * player: PlayerId
        /// <summary>The named card is not on the field where the event requires it.</summary>
        | CardNotOnField of cardId: CardId
        /// <summary>The event targeted a field zone kind that does not apply (for example summon into a spell/trap zone).</summary>
        | InvalidZoneKind of zone: FieldZone
        /// <summary>Placement into a zone that already holds a card.</summary>
        | ZoneOccupied of zone: FieldZone * player: PlayerId
        /// <summary>No zone map entry for the named player.</summary>
        | PlayerZonesMissing of player: PlayerId
        /// <summary>A deck look or reorder referenced a card (or count) not available under additional visibility / deck top.</summary>
        | VisibilityCardMissing of cardId: CardId
        /// <summary>Deck look requested more cards than remain in the deck (or a zero count).</summary>
        | DeckLookInvalid of player: PlayerId * requested: int * available: int
        /// <summary>Placing a looked card on deck top is only valid for a private visibility entry.</summary>
        | VisibilityScopeInvalid of cardId: CardId
        /// <summary>Chain resolve referenced a card id that is not on the board chain.</summary>
        /// <remarks>Reserved for when missing <c>Resolved</c> becomes an error; apply currently treats missing links as idempotent.</remarks>
        | ChainLinkMissing of cardId: CardId
        /// <summary>Reveal/unreveal could not find the card (or had no visibility entry to clear).</summary>
        | VisibilityUpdateFailed of cardId: CardId

    /// <summary>
    /// Builds a <see cref="T:YugiohBot.Board.Board.BoardState"/> with empty chain, no game-over, and no additional visibility.
    /// </summary>
    /// <param name="firstPlayer">Player whose turn it is.</param>
    /// <param name="turnNumber">Current turn number.</param>
    /// <param name="phase">Current phase.</param>
    /// <param name="zones">Per-player zones already populated with <see cref="T:YugiohBot.Board.CardData"/>.</param>
    /// <param name="lifePoints">Per-player life points.</param>
    /// <returns>A board snapshot ready for apply.</returns>
    /// <remarks>Does not shuffle, deal, or run duel orchestration.</remarks>
    /// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
    /// <seealso cref="M:YugiohBot.Board.Board.apply(YugiohBot.Board.Board.BoardState,YugiohBot.Board.Events)"/>
    val create:
        firstPlayer: PlayerId ->
        turnNumber: int ->
        phase: Phase ->
        zones: Map<PlayerId, PlayerZones> ->
        lifePoints: Map<PlayerId, int> ->
        BoardState

    /// <summary>Applies an ordered list of <see cref="T:YugiohBot.Board.Event"/> values to a board snapshot.</summary>
    /// <param name="state">Current board state.</param>
    /// <param name="events">Events to apply in order.</param>
    /// <returns>
    /// <c>Ok</c> with the updated board, or <c>Error</c> with
    /// <see cref="T:YugiohBot.Board.Board.BoardError"/> when an event is mechanically illegal.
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
    /// <seealso cref="T:YugiohBot.Board.Board.BoardError"/>
    val apply: BoardState -> Events -> Result<BoardState, BoardError>