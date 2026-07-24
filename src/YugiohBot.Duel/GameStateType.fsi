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
    /// <summary>Card that opened the pending input chain (effect owner).</summary>
    sourceCardId: CardId
    choices: GameAction list
    continueWith: GameAction -> Result<ActionResolution, GameError>
}

/// <summary>Card behaviour bundle: identity, printed info, eligibility, and effect hooks.</summary>
[<NoEquality; NoComparison>]
type Card = {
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

    /// <summary>Whether this card may be activated in the current state.</summary>
    /// <returns><c>true</c> when activation is legal; otherwise <c>false</c>.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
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
    /// Reactive effect text for a single <see cref="T:YugiohBot.Duel.GameEvent"/>.
    /// May return <see cref="F:YugiohBot.Duel.ActionResolution.AwaitingInput"/> for player input chains.
    /// </summary>
    /// <returns><see cref="T:YugiohBot.Duel.ActionResolution"/> describing trigger outcomes.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Duel.GameEvent"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    triggerEffect: GameState -> GameEvent -> ActionResolution

    /// <summary>
    /// Ongoing buff reconciliation pass.
    /// Must return <see cref="F:YugiohBot.Duel.ActionResolution.Resolved"/> only;
    /// <see cref="F:YugiohBot.Duel.ActionResolution.AwaitingInput"/> is ignored during the continuous pass.
    /// </summary>
    /// <returns><see cref="T:YugiohBot.Duel.ActionResolution"/> describing continuous effect outcomes.</returns>
    /// <seealso cref="T:YugiohBot.Duel.GameState"/>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    continuousEffect: GameState -> ActionResolution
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
