namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>Player-chosen action the engine may apply to the current <see cref="T:YugiohBot.Duel.GameState"/>.</summary>
/// <remarks>
/// Covers summoning, battle, spell/trap placement and activation, zone selection,
/// and phase advancement. Invalid combinations are rejected with <see cref="T:YugiohBot.Duel.GameError"/>.
/// </remarks>
type GameAction =
    /// <summary>Normal summon a monster from hand in face-up attack position.</summary>
    | NormalSummon of handCardId: CardId
    /// <summary>Set a monster or spell/trap from hand face-down.</summary>
    | Set of handCardId: CardId
    /// <summary>Choose a pending resolution target (card, player, or zone).</summary>
    | SelectTarget of target: Target
    /// <summary>Flip summon a face-down defense monster to face-up attack.</summary>
    | FlipSummon of cardId: CardId
    /// <summary>Switch a face-up monster between attack and defense position.</summary>
    | ChangePosition of cardId: CardId
    /// <summary>Advance to a new turn phase.</summary>
    | ChangePhase of phase: Phase
    /// <summary>Declare an attack with a field monster.</summary>
    | Attack of attackerCardId: CardId * target: AttackTarget
    /// <summary>Activate a spell or trap from the field or hand.</summary>
    | Activate of cardId: CardId
    /// <summary>Special summon a monster from hand (resolution chain follows).</summary>
    | SpecialSummon of handCardId: CardId
    /// <summary>Choose face-up attack or face-up defense during a special summon chain.</summary>
    | SelectSummonPosition of position: Position
    /// <summary>
    /// Decline to activate a fast effect during a response window.
    /// Not legal while idle; rejected with <see cref="F:YugiohBot.Duel.GameError.ActionNotAvailable"/>.
    /// </summary>
    | Pass

/// <summary>Observable outcome emitted when an action or effect resolves.</summary>
/// <remarks>
/// Events are accumulated into <see cref="T:YugiohBot.Duel.Events"/> lists and folded into
/// <see cref="T:YugiohBot.Duel.GameState"/> updates.
/// </remarks>
type GameEvent =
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
    /// <see cref="F:YugiohBot.Board.Phase.DrawPhase"/> applies this internally for the active player.
    /// Effect draws (for example Skelengel) emit it as a normal resolve event.
    /// </remarks>
    | Drawn of player: PlayerId * count: int
    /// <summary>
    /// Snapshot a field card into <see cref="T:YugiohBot.Duel.GameState.AdditionalVisibility"/>
    /// with <see cref="F:YugiohBot.Duel.VisibilityScope.Public"/> scope.
    /// </summary>
    /// <param name="cardId">Field card to reveal. Missing card is a no-op.</param>
    | Revealed of cardId: CardId
    /// <summary>
    /// Remove <see cref="T:YugiohBot.Duel.AdditionalVisibility"/> entries for a card id.
    /// Does not change the card's field position.
    /// </summary>
    /// <param name="cardId">Card whose visibility entries are cleared. Absent entries are a no-op.</param>
    | Unrevealed of cardId: CardId
    | Activated of cardId: CardId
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
    /// Apply-only; skips trigger and continuous effect passes.
    /// <see cref="F:YugiohBot.Board.Phase.DrawPhase"/> also draws for the active player by applying
    /// <see cref="F:YugiohBot.Duel.GameEvent.Drawn"/> internally.
    /// <see cref="F:YugiohBot.Board.Phase.EndPhase"/> also advances turn (PlayerTurn, ActivePlayer, TurnNumber).
    /// </remarks>
    | PhaseChanged of phase: Phase
    /// <summary>Control event: the duel ended.</summary>
    /// <param name="winner">The winning player.</param>
    /// <param name="reason">Why the duel ended.</param>
    /// <remarks>Apply-only; skips trigger and continuous effect passes.</remarks>
    | GameOver of winner: PlayerId * reason: GameEndReason

/// <summary>Ordered list of resolved <see cref="T:YugiohBot.Duel.GameEvent"/> values.</summary>
type Events = GameEvent list

/// <summary>Validation failure when applying a <see cref="T:YugiohBot.Duel.GameAction"/>.</summary>
/// <remarks>
/// Each case names a specific rule violation, such as illegal zone state,
/// exhausted once-per-turn limits, or invalid battle declarations.
/// </remarks>
type GameError =
    | GameIsOver
    | ActionNotAvailable of GameAction
    | CardNotInHand of CardId
    | ZoneOccupied of zoneIndex: int
    | ZoneEmpty of zoneIndex: int
    | NotAMonster of CardId
    | NormalSummonAlreadyUsed
    | MonsterSummonedThisTurn of cardId: CardId
    | PositionAlreadyChanged of cardId: CardId
    | InvalidPositionForFlip of cardId: CardId
    | InvalidPositionForChange of cardId: CardId
    | BattlePhaseNotAllowedOnTurnOne
    | InvalidZoneIndex of zoneIndex: int
    | MonsterAlreadyAttacked of cardId: CardId
    | AttackerNotInAttackPosition of cardId: CardId
    | DirectAttackNotAllowed
    | DefenderNotFound of cardId: CardId
    | CannotAttackOwnMonster of cardId: CardId
    | CardNotOnField of CardId
    /// <summary>The card cannot be activated in the current state.</summary>
    /// <param name="cardId">The card that was illegally activated.</param>
    | CannotActivate of cardId: CardId
    | NoEmptySpellTrapZone
    | SpellTrapZoneOccupied of zoneIndex: int
    | SpellTrapZoneEmpty of zoneIndex: int
    | CardNotFaceDown of cardId: CardId
    | CardAlreadyFaceUp of cardId: CardId
    /// <summary>Chosen <see cref="T:YugiohBot.Board.Target"/> is not among the pending resolution choices.</summary>
    /// <param name="target">The target the player selected.</param>
    | InvalidSelectTarget of target: Target
