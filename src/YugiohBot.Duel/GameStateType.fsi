namespace YugiohBot.Duel

/// <summary>Where a card instance resides in the duel.</summary>
type CardLocation =
    | InHand of player: PlayerId
    | OnField of player: PlayerId * zone: FieldZone
    | InGraveyard of player: PlayerId
    | InDeck of player: PlayerId
    | NotFound

/// <summary>Outcome of applying a card action or resolving an effect chain.</summary>
and [<NoEquality; NoComparison>] ActionResolution =
    | Resolved of events: Events
    | AwaitingInput of
        events: Events *
        choices: GameAction list *
        continueWith: (GameAction -> Result<ActionResolution, GameError>)

/// <summary>Paused resolution waiting for a follow-up <see cref="T:YugiohBot.Duel.GameAction"/> choice.</summary>
and [<NoEquality; NoComparison>] PendingResolution = {
    choices: GameAction list
    continueWith: GameAction -> Result<ActionResolution, GameError>
}

/// <summary>Card behaviour bundle: identity, printed info, and per-card effect hooks.</summary>
[<NoEquality; NoComparison>]
type Card = {
    id: CardId
    info: CardInfo

    /// <summary>Whether this card may be normal summoned in the current state.</summary>
    /// <returns><c>true</c> when a normal summon is legal; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    canNormalSummon: GameState -> bool

    /// <summary>Whether this card may be set face-down in the current state.</summary>
    /// <returns><c>true</c> when a normal set is legal; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    canNormalSet: GameState -> bool

    /// <summary>Whether this card may be flip summoned in the current state.</summary>
    /// <returns><c>true</c> when a flip summon is legal; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    canFlipSummon: GameState -> bool

    /// <summary>Whether this card may change battle position in the current state.</summary>
    /// <returns><c>true</c> when a position change is legal; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    canChangePosition: GameState -> bool

    /// <summary>Whether this card may declare an attack in the current state.</summary>
    /// <returns><c>true</c> when an attack declaration is legal; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    canAttack: GameState -> bool

    /// <summary>Whether this card may be activated in the current state.</summary>
    /// <returns><c>true</c> when activation is legal; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    canActivate: GameState -> bool

    /// <summary>Whether this spell or trap may be set from the hand in the current state.</summary>
    /// <returns><c>true</c> when setting is legal; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    canSetSpellTrap: GameState -> bool

    /// <summary>Resolves a normal summon for this card.</summary>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// </returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    normalSummon: GameState -> Result<ActionResolution, GameError>

    /// <summary>Resolves setting this monster face-down.</summary>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// </returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    normalSet: GameState -> Result<ActionResolution, GameError>

    /// <summary>Resolves a flip summon for this card.</summary>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// </returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    flipSummon: GameState -> Result<ActionResolution, GameError>

    /// <summary>Resolves a battle position change for this card.</summary>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// </returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    changePosition: GameState -> Result<ActionResolution, GameError>

    /// <summary>Resolves flip effects triggered when this card is flipped face-up.</summary>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// </returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    resolveFlip: GameState -> Result<ActionResolution, GameError>

    /// <summary>Resolves effects triggered when this monster changes to face-up Attack Position.</summary>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// </returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    resolveChangeToAttack: GameState -> Result<ActionResolution, GameError>

    /// <summary>Resolves effects triggered when this monster changes to face-up Defense Position.</summary>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// </returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    /// <seealso cref="T:YugiohBot.Duel.GameError"/>
    resolveChangeToDefense: GameState -> Result<ActionResolution, GameError>

    /// <summary>Activates this card from the field or hand.</summary>
    /// <returns>
    /// <c>Ok</c> with <see cref="T:YugiohBot.Duel.ActionResolution"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// </returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    activate: GameState -> Result<ActionResolution, GameError>

    /// <summary>
    /// Emits additional events when this card is destroyed.
    /// Does not perform the graveyard move itself; the <see cref="T:YugiohBot.Duel.GameEvent"/> pipeline handles that.
    /// </summary>
    /// <returns><see cref="T:YugiohBot.Duel.ActionResolution"/> describing additional destruction outcomes.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    onDestroyed: GameState -> ActionResolution

    /// <summary>
    /// Emits additional events when this card is tributed.
    /// Does not perform the graveyard move itself; the <see cref="T:YugiohBot.Duel.GameEvent"/> pipeline handles that.
    /// </summary>
    /// <returns><see cref="T:YugiohBot.Duel.ActionResolution"/> describing additional tribute outcomes.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    onTributed: GameState -> ActionResolution

    /// <summary>
    /// Resolves ongoing effects triggered by a single game event.
    /// Called after each applied event for every card on the field;
    /// returned events are folded immediately and may trigger further continuous effects.
    /// </summary>
    /// <returns><see cref="T:YugiohBot.Duel.ActionResolution"/> describing continuous effect outcomes.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Duel.GameEvent"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    continuousEffect: GameState -> GameEvent -> ActionResolution
}

/// <summary>Extra cards visible to one player outside normal public zones.</summary>
and [<NoEquality; NoComparison>] AdditionalVisibility = {
    lookedCards: Card list
    visibleTo: PlayerId
}

/// <summary>Spell or trap occupying a spell/trap or field zone.</summary>
and [<NoEquality; NoComparison>] FieldSpellTrap = {
    Card: Card
    Position: SpellTrapPosition
    SetOnTurn: int option
    EquippedTo: CardId option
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

/// <summary>Complete observable state of an in-progress or finished duel.</summary>
and [<NoEquality; NoComparison>] GameState = {
    PlayerTurn: PlayerId
    ActivePlayer: PlayerId
    TurnNumber: int
    Phase: Phase
    Zones: Map<PlayerId, PlayerZones>
    LifePoints: Map<PlayerId, int>
    GameOver: (PlayerId * GameEndReason) option
    PendingResolution: PendingResolution option
    AdditionalVisibility: AdditionalVisibility option
}
