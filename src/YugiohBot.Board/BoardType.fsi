namespace YugiohBot.Board

/// <summary>Identifies which duelist is acting or owns a zone.</summary>
type PlayerId =
    | Player1
    | Player2

/// <summary>Total two-player value: both entries always present.</summary>
type PlayerPair<'T> = {
    Player1: 'T
    Player2: 'T
}

module PlayerPair =
    /// <summary>Returns the value for <paramref name="player"/>.</summary>
    val get: player: PlayerId -> pair: PlayerPair<'T> -> 'T
    /// <summary>Maps both entries with the same function.</summary>
    val map: mapping: ('T -> 'U) -> pair: PlayerPair<'T> -> PlayerPair<'U>
    /// <summary>Maps both entries with a function that also receives the player.</summary>
    val mapByPlayer: mapping: (PlayerId -> 'T -> 'U) -> pair: PlayerPair<'T> -> PlayerPair<'U>
    /// <summary>Lists both entries as (player, value) pairs.</summary>
    val toList: pair: PlayerPair<'T> -> (PlayerId * 'T) list

/// <summary>Battle position of a monster on the field.</summary>
type Position =
    | FaceUpAttack
    | FaceUpDefense
    | FaceDownDefense

/// <summary>Monster attribute used by card definitions and effects.</summary>
type Attribute =
    | Dark
    | Light
    | Earth
    | Water
    | Fire
    | Wind

/// <summary>Monster type used by card definitions and effect filters.</summary>
type MonsterType =
    | Insect
    | Beast
    | Plant
    | BeastWarrior
    | Warrior
    | Zombie
    | Dragon
    | Dinosaur
    | Fish
    | Machine
    | Fiend
    | Rock
    | Spellcaster
    | Aqua
    | Fairy

/// <summary>Spell card category.</summary>
type SpellType =
    | Normal
    | Field
    | Equip

/// <summary>Trap card category.</summary>
type TrapType =
    /// <summary>Normal trap (spell speed 2).</summary>
    | Normal

/// <summary>Face-up or face-down state of a spell or trap on the field.</summary>
type SpellTrapPosition =
    | FaceDown
    | FaceUp

/// <summary>Location on the field identified by zone kind and index.</summary>
type FieldZone =
    | MonsterZone of index: int
    | SpellTrapZone of index: int
    | FieldSpellZone

/// <summary>Unique identifier for a card instance in a duel.</summary>
type CardId = System.Guid

/// <summary>Stat modification applied to a field monster, tagged with its source card.</summary>
type Modification =
    | AttackIncrease of amount: int * sourceCard: CardId
    | AttackDecrease of amount: int * sourceCard: CardId
    | DefenseIncrease of amount: int * sourceCard: CardId
    | DefenseDecrease of amount: int * sourceCard: CardId
    | SwapAttackAndDefense of sourceCard: CardId
    /// <summary>
    /// Replaces the monster's printed ATK/DEF as the base before swap and numeric mods.
    /// When multiple are present, the last applied wins.
    /// </summary>
    | OriginalAttackDefense of attack: int * defense: int * sourceCard: CardId

/// <summary>Printed card data for monsters, spells, and traps.</summary>
type CardInfo =
    | Monster of
        name: string * attack: int * defense: int * level: int * monsterType: MonsterType * attribute: Attribute
    | Spell of name: string * spellType: SpellType
    | Trap of name: string * trapType: TrapType

/// <summary>Identity and printed info for a card instance on the board (no effect hooks).</summary>
type CardData = {
    id: CardId
    info: CardInfo
}

/// <summary>Attack declaration target: a defending monster or a direct attack.</summary>
type AttackTarget =
    | Monster of defenderCardId: CardId
    | Direct

/// <summary>Sub-step within battle damage resolution.</summary>
type DamageTiming =
    | Start
    | BeforeDamageCalculation
    | DamageCalculation of flipped: CardId option
    | AfterDamageCalculation of flipped: CardId option * destroyed: CardId[]
    | End of destroyed: CardId[]

/// <summary>Context for an in-progress attack declaration or damage step.</summary>
type AttackContext = {
    attackerId: CardId
    target: AttackTarget
}

/// <summary>Sub-step within the battle phase.</summary>
type BattleStep =
    | Start
    | Battle
    | Damage of context: AttackContext * timing: DamageTiming
    | End

/// <summary>Current turn phase of the duel.</summary>
type Phase =
    | DrawPhase
    | StandbyPhase
    | MainPhase1
    | BattlePhase of BattleStep
    | MainPhase2
    | EndPhase

/// <summary>Resolution target offered during a pending select-target chain.</summary>
/// <remarks>
/// Covers card, player, monster-zone, and spell/trap-zone selections unified under the duel
/// <c>SelectTarget</c> action.
/// </remarks>
type Target =
    /// <summary>A specific card instance (tribute, equip, or deck reorder).</summary>
    | Card of cardId: CardId
    /// <summary>A duelist (for example life-gain target selection).</summary>
    | Player of player: PlayerId
    /// <summary>An empty monster zone index on the active player's field.</summary>
    | MonsterZone of zoneIndex: int
    /// <summary>An empty spell/trap zone index on the active player's field.</summary>
    | SpellTrapZone of zoneIndex: int

/// <summary>Reason the duel ended.</summary>
type GameEndReason =
    | DeckOut of Loser: PlayerId
    | LifePointsDepleted of Loser: PlayerId

/// <summary>Who may see an additional-visibility entry.</summary>
/// <seealso cref="T:YugiohBot.Board.Board.AdditionalVisibility"/>
/// <seealso cref="T:YugiohBot.Board.PlayerId"/>
type VisibilityScope =
    /// <summary>Visible only to the named player (for example a private deck look).</summary>
    | Private of PlayerId
    /// <summary>Visible to all players (for example a public reveal).</summary>
    | Public

/// <summary>Observable mechanical outcome applied to a <see cref="T:YugiohBot.Board.Board.BoardState"/>.</summary>
/// <remarks>
/// Events are accumulated into <see cref="T:YugiohBot.Board.Events"/> lists and folded by
/// <see cref="M:YugiohBot.Board.Board.apply(YugiohBot.Board.Board.BoardState,YugiohBot.Board.Events)"/>.
/// Placement events carry an explicit <see cref="T:YugiohBot.Board.FieldZone"/> and controller
/// <see cref="T:YugiohBot.Board.PlayerId"/>.
/// </remarks>
type Event =
    | Tributed of cardId: CardId
    /// <summary>Monster normal summoned from hand into a monster zone (face-up attack).</summary>
    /// <param name="cardId">The card instance leaving the hand.</param>
    /// <param name="zone">Destination zone; must be a <see cref="F:YugiohBot.Board.FieldZone.MonsterZone"/>.</param>
    /// <param name="player">Controller receiving the summon.</param>
    /// <remarks>Consumes the normal summon for the turn. Non-monster zones yield <c>BoardError.InvalidZoneKind</c>.</remarks>
    | Summoned of cardId: CardId * zone: FieldZone * player: PlayerId
    /// <summary>Monster special summoned from hand into a monster zone in the chosen face-up position.</summary>
    /// <param name="cardId">The card instance leaving the hand.</param>
    /// <param name="zone">Destination zone; must be a <see cref="F:YugiohBot.Board.FieldZone.MonsterZone"/>.</param>
    /// <param name="player">Controller receiving the summon.</param>
    /// <param name="position">Face-up attack or face-up defense.</param>
    /// <remarks>Does not consume the normal summon for the turn. Non-monster zones yield <c>BoardError.InvalidZoneKind</c>.</remarks>
    | SpecialSummoned of cardId: CardId * zone: FieldZone * player: PlayerId * position: Position
    /// <summary>Card set face-down from hand into the named field zone.</summary>
    /// <param name="cardId">The card instance leaving the hand.</param>
    /// <param name="zone">Destination monster, spell/trap, or field-spell zone.</param>
    /// <param name="player">Controller placing the card.</param>
    /// <remarks>
    /// Monster zones use face-down defense and consume the normal summon.
    /// Spell/trap and field-spell zones use face-down spell/trap position.
    /// </remarks>
    | Set of cardId: CardId * zone: FieldZone * player: PlayerId
    | FlipSummoned of cardId: CardId
    | Flipped of cardId: CardId
    | ChangedPosition of cardId: CardId
    | DeclaredAttack of attackerCardId: CardId * target: AttackTarget
    | LifePointsLost of player: PlayerId * amount: int
    /// <summary>
    /// Look at top deck cards for <paramref name="player"/>; <paramref name="sourceCardId"/> is the effect source.
    /// </summary>
    /// <param name="player">Controller whose deck was looked at.</param>
    /// <param name="cardIds">Looked card ids in deck-top order.</param>
    /// <param name="sourceCardId">Effect source that initiated the look (gates follow-up reorder).</param>
    | LookedAtDeck of player: PlayerId * cardIds: CardId list * sourceCardId: CardId
    | PlacedOnDeckTop of cardId: CardId
    /// <summary>
    /// Draw cards from a player's deck into their hand.
    /// Empty deck ends the duel via <see cref="F:YugiohBot.Board.GameEndReason.DeckOut"/>.
    /// </summary>
    /// <param name="player">Controller whose deck is drawn from.</param>
    /// <param name="count">Number of cards to draw.</param>
    /// <remarks>
    /// Duel orchestration emits this for the turn player after <see cref="F:YugiohBot.Board.Event.EnterDrawPhase"/>
    /// when <c>TurnNumber &gt; 1</c>.
    /// Effect draws (for example Skelengel) emit it as a normal resolve event.
    /// </remarks>
    | Drawn of player: PlayerId * count: int
    /// <summary>
    /// Snapshot a field card into board additional visibility
    /// with <see cref="F:YugiohBot.Board.VisibilityScope.Public"/> scope.
    /// </summary>
    /// <param name="cardId">Field card to reveal. Missing card yields <c>BoardError.VisibilityUpdateFailed</c>.</param>
    | Revealed of cardId: CardId
    /// <summary>
    /// Remove additional-visibility entries for a card id.
    /// Does not change the card's field position.
    /// </summary>
    /// <param name="cardId">Card whose visibility entries are cleared. Absent entries yield <c>BoardError.VisibilityUpdateFailed</c>.</param>
    | Unrevealed of cardId: CardId
    /// <summary>
    /// Spell or trap activated: place face-up from hand into <paramref name="zone"/> when needed,
    /// or flip an already-set card face-up, then append <paramref name="cardId"/> to
    /// <see cref="P:YugiohBot.Board.Board.BoardState.Chain"/>.
    /// </summary>
    /// <param name="cardId">Activating card id.</param>
    /// <param name="zone">Spell/trap or field-spell destination (or current location).</param>
    /// <param name="player">Controller of the activation.</param>
    /// <remarks>Monster zones and missing cards yield <see cref="T:YugiohBot.Board.Board.BoardError"/>.</remarks>
    | Activated of cardId: CardId * zone: FieldZone * player: PlayerId
    /// <summary>
    /// Chain link finished resolving; remove the matching <paramref name="cardId"/> from
    /// <see cref="P:YugiohBot.Board.Board.BoardState.Chain"/> (LIFO among duplicates).
    /// </summary>
    /// <param name="cardId">Activating card id of the resolved link.</param>
    /// <remarks>
    /// Missing link is idempotent (board unchanged). Duel open-chain bodies stay aligned by emitting this when a link completes.
    /// </remarks>
    | Resolved of cardId: CardId
    | LifePointsGained of player: PlayerId * amount: int
    /// <summary>Card was destroyed and sent to the graveyard from the field.</summary>
    | Destroyed of cardId: CardId
    /// <summary>Field monster was returned to the end of its owner's hand.</summary>
    | ReturnedToHand of cardId: CardId
    | ModificationApplied of monsterCardId: CardId * modification: Modification
    | ModificationRemoved of monsterCardId: CardId * sourceCard: CardId
    /// <summary>
    /// Advance the turn: <c>PlayerTurn</c> becomes the opponent and <c>TurnNumber</c> increments by one.
    /// </summary>
    /// <remarks>Does not change <see cref="P:YugiohBot.Board.Board.BoardState.Phase"/>.</remarks>
    | TurnEnded
    | Equipped of equipCardId: CardId * monsterCardId: CardId
    /// <summary>Enter Draw Phase.</summary>
    /// <remarks>Sets <see cref="P:YugiohBot.Board.Board.BoardState.Phase"/> to <see cref="F:YugiohBot.Board.Phase.DrawPhase"/>.</remarks>
    | EnterDrawPhase
    /// <summary>Enter Main Phase 1.</summary>
    /// <remarks>Sets <see cref="P:YugiohBot.Board.Board.BoardState.Phase"/> to <see cref="F:YugiohBot.Board.Phase.MainPhase1"/>.</remarks>
    | EnterMainPhase1
    /// <summary>Enter Battle Phase Start.</summary>
    /// <remarks>Sets phase to <see cref="F:YugiohBot.Board.BattleStep.Start"/>.</remarks>
    | EnterBattlePhaseStart
    /// <summary>Enter Battle Step (idle attack declaration).</summary>
    /// <remarks>Sets phase to <see cref="F:YugiohBot.Board.BattleStep.Battle"/>.</remarks>
    | EnterBattleStep
    /// <summary>Enter Battle Phase End.</summary>
    /// <remarks>Sets phase to <see cref="F:YugiohBot.Board.BattleStep.End"/>.</remarks>
    | EnterBattlePhaseEnd
    /// <summary>Enter Main Phase 2.</summary>
    /// <remarks>Sets <see cref="P:YugiohBot.Board.Board.BoardState.Phase"/> to <see cref="F:YugiohBot.Board.Phase.MainPhase2"/>.</remarks>
    | EnterMainPhase2
    /// <summary>Enter End Phase.</summary>
    /// <remarks>Sets <see cref="P:YugiohBot.Board.Board.BoardState.Phase"/> to <see cref="F:YugiohBot.Board.Phase.EndPhase"/>.</remarks>
    | EnterEndPhase
    /// <summary>Enter damage step Start for the given attack context.</summary>
    /// <param name="context">Attacker and target for this damage step.</param>
    /// <remarks>
    /// Sets <see cref="P:YugiohBot.Board.Board.BoardState.Phase"/> to
    /// <see cref="F:YugiohBot.Board.BattleStep.Damage"/> with
    /// <see cref="F:YugiohBot.Board.DamageTiming.Start"/>.
    /// </remarks>
    | EnterStartOfDamageStep of context: AttackContext
    /// <summary>Enter Before Damage Calculation for the given attack context.</summary>
    /// <param name="context">Attacker and target for this damage step.</param>
    | EnterBeforeDamageCalculation of context: AttackContext
    /// <summary>Enter Damage Calculation for the given attack context.</summary>
    /// <param name="context">Attacker and target for this damage step.</param>
    /// <param name="flipped">Face-down defender flipped before calculation, if any.</param>
    | EnterDamageCalculation of context: AttackContext * flipped: CardId option
    /// <summary>Enter After Damage Calculation for the given attack context.</summary>
    /// <param name="context">Attacker and target for this damage step.</param>
    /// <param name="flipped">Face-down defender flipped before calculation, if any.</param>
    /// <param name="destroyed">Card ids destroyed by this battle (applied at End).</param>
    | EnterAfterDamageCalculation of context: AttackContext * flipped: CardId option * destroyed: CardId[]
    /// <summary>Enter End of Damage Step for the given attack context.</summary>
    /// <param name="context">Attacker and target for this damage step.</param>
    /// <param name="destroyed">Card ids destroyed by this battle.</param>
    | EnterEndOfDamageStep of context: AttackContext * destroyed: CardId[]
    /// <summary>Control event: the duel ended.</summary>
    /// <param name="winner">The winning player.</param>
    /// <param name="reason">Why the duel ended.</param>
    /// <remarks>Apply-only; skips trigger and continuous effect passes in the duel layer.</remarks>
    | GameOver of winner: PlayerId * reason: GameEndReason

/// <summary>Ordered list of <see cref="T:YugiohBot.Board.Event"/> values.</summary>
type Events = Event list