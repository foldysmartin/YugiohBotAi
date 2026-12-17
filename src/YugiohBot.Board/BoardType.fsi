namespace YugiohBot.Board

open YugiohBot.ValueObjects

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
    /// <summary>Replaces the value for <paramref name="player"/>; the other entry is unchanged.</summary>
    val set: player: PlayerId -> value: 'T -> pair: PlayerPair<'T> -> PlayerPair<'T>
    /// <summary>Applies <paramref name="mapping"/> to the value for <paramref name="player"/> only.</summary>
    val update: player: PlayerId -> mapping: ('T -> 'T) -> pair: PlayerPair<'T> -> PlayerPair<'T>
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

/// <summary>
/// Mechanical failure applying an <see cref="T:YugiohBot.Board.Event"/> to a
/// <see cref="T:YugiohBot.Board.Board.BoardState"/>, or addressing a <see cref="T:YugiohBot.Board.ZoneRow`1"/>.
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
    /// <summary>A zone index outside 0-4.</summary>
    | InvalidZoneIndex of zoneIndex: int
    /// <summary>A zone row was built from a list that did not have exactly five slots.</summary>
    | InvalidZoneRowLength of actual: int
    /// <summary>A deck look or reorder referenced a card (or count) not available under additional visibility / deck top.</summary>
    | VisibilityCardMissing of cardId: CardId
    /// <summary>Deck look requested more cards than remain in the deck (or a zero count).</summary>
    | DeckLookInvalid of player: PlayerId * requested: int * available: int
    /// <summary>Placing a looked card on deck top is only valid for a private visibility entry.</summary>
    | VisibilityScopeInvalid of cardId: CardId
    /// <summary>Reveal/unreveal could not find the card (or had no visibility entry to clear).</summary>
    | VisibilityUpdateFailed of cardId: CardId

/// <summary>Fixed-width row of five zone slots, each empty or holding one occupant.</summary>
/// <remarks>Functions that walk the row visit occupants only; empty slots are skipped.</remarks>
type ZoneRow<'T> = private ZoneRow of 'T option list

/// <summary>Operations on <see cref="T:YugiohBot.Board.ZoneRow`1"/>; names follow the FSharp.Core <c>List</c> module.</summary>
/// <remarks>
/// Deliberate differences from <c>List</c>: there is no <c>length</c> (always five), and
/// <c>item</c>/<c>updateAt</c> return <c>Result</c> instead of throwing.
/// </remarks>
module ZoneRow =
    /// <summary>A row with all five slots empty.</summary>
    val empty<'T> : ZoneRow<'T>
    /// <summary>Builds a row from exactly five slots.</summary>
    /// <param name="slots">The slots in index order; <c>None</c> is an empty slot.</param>
    /// <returns>The row, or <see cref="T:YugiohBot.Board.BoardError"/> <c>InvalidZoneRowLength</c> when the list is not length five.</returns>
    val ofList: slots: 'T option list -> Result<ZoneRow<'T>, BoardError>
    /// <summary>Lists the five slots in index order.</summary>
    val toList: row: ZoneRow<'T> -> 'T option list
    /// <summary>Reads one slot.</summary>
    /// <param name="index">Slot index, 0-4.</param>
    /// <param name="row">The row to read.</param>
    /// <returns>The slot, or <c>InvalidZoneIndex</c> for an index outside 0-4.</returns>
    val item: index: int -> row: ZoneRow<'T> -> Result<'T option, BoardError>
    /// <summary>Replaces one slot.</summary>
    /// <param name="index">Slot index, 0-4.</param>
    /// <param name="slot">The new slot contents; <c>None</c> empties the slot.</param>
    /// <param name="row">The row to update.</param>
    /// <returns>The updated row, or <c>InvalidZoneIndex</c> for an index outside 0-4.</returns>
    val updateAt: index: int -> slot: 'T option -> row: ZoneRow<'T> -> Result<ZoneRow<'T>, BoardError>
    /// <summary>Maps every occupant; empty slots stay empty.</summary>
    val map: mapping: ('T -> 'U) -> row: ZoneRow<'T> -> ZoneRow<'U>
    /// <summary>Lists the occupants with their slot indices, in index order.</summary>
    val indexed: row: ZoneRow<'T> -> (int * 'T) list
    /// <summary>Lists the indices of the empty slots, in index order.</summary>
    val emptyIndices: row: ZoneRow<'T> -> int list
    /// <summary>Applies <paramref name="chooser"/> to each occupant and keeps the <c>Some</c> results.</summary>
    val choose: chooser: ('T -> 'U option) -> row: ZoneRow<'T> -> 'U list
    /// <summary>Returns the first <c>Some</c> that <paramref name="chooser"/> yields over the occupants.</summary>
    val tryPick: chooser: ('T -> 'U option) -> row: ZoneRow<'T> -> 'U option
    /// <summary>Returns the first occupant satisfying <paramref name="predicate"/>.</summary>
    val tryFind: predicate: ('T -> bool) -> row: ZoneRow<'T> -> 'T option
    /// <summary>True when some occupant satisfies <paramref name="predicate"/>.</summary>
    val exists: predicate: ('T -> bool) -> row: ZoneRow<'T> -> bool
    /// <summary>True when every occupant satisfies <paramref name="predicate"/> (vacuously true for an empty row).</summary>
    val forall: predicate: ('T -> bool) -> row: ZoneRow<'T> -> bool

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
    /// <remarks>Consumes the normal summon for the turn. Non-monster zones yield <c>InvalidZoneKind</c>.</remarks>
    | Summoned of cardId: CardId * zone: FieldZone * player: PlayerId
    /// <summary>Monster special summoned from hand into a monster zone in the chosen face-up position.</summary>
    /// <param name="cardId">The card instance leaving the hand.</param>
    /// <param name="zone">Destination zone; must be a <see cref="F:YugiohBot.Board.FieldZone.MonsterZone"/>.</param>
    /// <param name="player">Controller receiving the summon.</param>
    /// <param name="position">Face-up attack or face-up defense.</param>
    /// <remarks>Does not consume the normal summon for the turn. Non-monster zones yield <c>InvalidZoneKind</c>.</remarks>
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
    | LifePointsLost of player: PlayerId * amount: Positive<int>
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
    | Drawn of player: PlayerId * count: Positive<int>
    /// <summary>
    /// Snapshot a field card into board additional visibility
    /// with <see cref="F:YugiohBot.Board.VisibilityScope.Public"/> scope.
    /// </summary>
    /// <param name="cardId">Field card to reveal. Missing card yields <c>VisibilityUpdateFailed</c>.</param>
    | Revealed of cardId: CardId
    /// <summary>
    /// Remove additional-visibility entries for a card id.
    /// Does not change the card's field position.
    /// </summary>
    /// <param name="cardId">Card whose visibility entries are cleared. Absent entries yield <c>VisibilityUpdateFailed</c>.</param>
    | Unrevealed of cardId: CardId
    /// <summary>
    /// Spell or trap activated: place face-up from hand into <paramref name="zone"/> when needed,
    /// or flip an already-set card face-up, then append <paramref name="cardId"/> to
    /// <see cref="P:YugiohBot.Board.Board.BoardState.Chain"/>.
    /// </summary>
    /// <param name="cardId">Activating card id.</param>
    /// <param name="zone">Spell/trap or field-spell destination (or current location).</param>
    /// <param name="player">Controller of the activation.</param>
    /// <remarks>Monster zones and missing cards yield <see cref="T:YugiohBot.Board.BoardError"/>.</remarks>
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
    | LifePointsGained of player: PlayerId * amount: Positive<int>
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