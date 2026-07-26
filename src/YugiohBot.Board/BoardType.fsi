namespace YugiohBot.Board

/// <summary>Identifies which duelist is acting or owns a zone.</summary>
type PlayerId =
    | Player1
    | Player2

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

/// <summary>Setup failure when creating a new duel.</summary>
type SetupError =
    | DeckTooSmall of PlayerId * required: int * actual: int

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
/// Case shapes remain emitter-compatible with the prior duel <c>GameEvent</c> surface until later migration prompts unify set/activate payloads.
/// </remarks>
type Event =
    | Tributed of cardId: CardId
    | Summoned of cardId: CardId * zoneIndex: int
    /// <summary>Monster special summoned from hand into a monster zone in the chosen face-up position.</summary>
    /// <param name="cardId">The card instance leaving the hand.</param>
    /// <param name="zoneIndex">Zero-based destination monster zone.</param>
    /// <param name="position">Face-up attack or face-up defense.</param>
    /// <remarks>Does not consume the normal summon for the turn.</remarks>
    | SpecialSummoned of cardId: CardId * zoneIndex: int * position: Position
    | Set of cardId: CardId * zoneIndex: int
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
    /// <see cref="F:YugiohBot.Board.Phase.DrawPhase"/> may apply this for the turn player.
    /// Effect draws (for example Skelengel) emit it as a normal resolve event.
    /// </remarks>
    | Drawn of player: PlayerId * count: int
    /// <summary>
    /// Snapshot a field card into board additional visibility
    /// with <see cref="F:YugiohBot.Board.VisibilityScope.Public"/> scope.
    /// </summary>
    /// <param name="cardId">Field card to reveal. Missing card is a no-op.</param>
    | Revealed of cardId: CardId
    /// <summary>
    /// Remove additional-visibility entries for a card id.
    /// Does not change the card's field position.
    /// </summary>
    /// <param name="cardId">Card whose visibility entries are cleared. Absent entries are a no-op.</param>
    | Unrevealed of cardId: CardId
    | Activated of cardId: CardId
    /// <summary>
    /// Chain link finished resolving; remove the matching <paramref name="cardId"/> from
    /// <see cref="P:YugiohBot.Board.Board.BoardState.Chain"/> (LIFO among duplicates).
    /// </summary>
    /// <param name="cardId">Activating card id of the resolved link.</param>
    /// <remarks>Missing link is a no-op. Duel open-chain bodies stay aligned by emitting this when a link completes.</remarks>
    | Resolved of cardId: CardId
    /// <summary>Spell or trap placed from hand into a spell/trap zone.</summary>
    /// <param name="cardId">The card instance placed on the field.</param>
    /// <param name="spellTrapZoneIndex">Zero-based index of the spell/trap zone.</param>
    /// <param name="position">Face-down when set; face-up when activated from hand.</param>
    | SpellTrapSet of cardId: CardId * spellTrapZoneIndex: int * position: SpellTrapPosition
    /// <summary>Field spell placed from hand into the field zone.</summary>
    /// <param name="cardId">The card instance placed on the field.</param>
    /// <param name="position">Face-down when set; face-up when activated from hand.</param>
    | FieldSpellSet of cardId: CardId * position: SpellTrapPosition
    | LifePointsGained of player: PlayerId * amount: int
    /// <summary>Card was destroyed and sent to the graveyard from the field.</summary>
    | Destroyed of cardId: CardId
    /// <summary>Field monster was returned to the end of its owner's hand.</summary>
    | ReturnedToHand of cardId: CardId
    | ModificationApplied of monsterCardId: CardId * modification: Modification
    | ModificationRemoved of monsterCardId: CardId * sourceCard: CardId
    | TurnEnded
    | Equipped of equipCardId: CardId * monsterCardId: CardId
    /// <summary>Control event: the duel phase changed.</summary>
    /// <param name="phase">The new active phase.</param>
    /// <remarks>
    /// Apply-only on the board; orchestration may still attach draw or turn-advance side effects until those are split into
    /// <see cref="F:YugiohBot.Board.Event.Drawn"/> and <see cref="F:YugiohBot.Board.Event.TurnEnded"/>.
    /// </remarks>
    | PhaseChanged of phase: Phase
    /// <summary>Control event: the duel ended.</summary>
    /// <param name="winner">The winning player.</param>
    /// <param name="reason">Why the duel ended.</param>
    /// <remarks>Apply-only; skips trigger and continuous effect passes in the duel layer.</remarks>
    | GameOver of winner: PlayerId * reason: GameEndReason

/// <summary>Ordered list of <see cref="T:YugiohBot.Board.Event"/> values.</summary>
type Events = Event list