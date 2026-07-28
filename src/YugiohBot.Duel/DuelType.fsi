namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>Player-chosen action the engine may apply to the current <see cref="T:YugiohBot.Duel.DuelState"/>.</summary>
/// <remarks>
/// Covers summoning, battle, spell/trap placement and activation, zone selection,
/// and phase advancement. Invalid combinations are rejected with <see cref="T:YugiohBot.Duel.DuelError"/>.
/// </remarks>
type Action =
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
    /// <summary>Leave the current phase and enter the Battle Phase.</summary>
    | EnterBattlePhase
    /// <summary>Leave the Battle Phase and enter Main Phase 2.</summary>
    | EnterMainPhase2
    /// <summary>Leave the current phase and enter the End Phase (then advance the turn).</summary>
    | EnterEndPhase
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
    /// Not legal while idle; rejected with <see cref="F:YugiohBot.Duel.DuelError.ActionNotAvailable"/>.
    /// </summary>
    | Pass

/// <summary>Validation failure when applying a <see cref="T:YugiohBot.Duel.Action"/>.</summary>
/// <remarks>
/// Each case names a specific rule violation, such as illegal zone state,
/// exhausted once-per-turn limits, or invalid battle declarations.
/// </remarks>
type DuelError =
    | GameIsOver
    | ActionNotAvailable of Action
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
    /// <summary>
    /// <see cref="M:YugiohBot.Board.Board.apply(YugiohBot.Board.Board.BoardState,YugiohBot.Board.Events)"/>
    /// rejected a mechanical event.
    /// </summary>
    /// <param name="error">The board-layer failure.</param>
    /// <seealso cref="T:YugiohBot.Board.Board.BoardError"/>
    | BoardApply of error: Board.BoardError
    /// <summary>
    /// A <c>TurnEnded</c> trigger returned <see cref="F:YugiohBot.Duel.ActionResolution.AwaitingInput"/>
    /// or would open a chain. Post-<c>TurnEnded</c> triggers must resolve as direct event folds only.
    /// </summary>
    /// <param name="cardId">The card whose <c>TurnEnded</c> trigger violated the contract.</param>
    /// <seealso cref="T:YugiohBot.Duel.ActionResolution"/>
    | IllegalTurnEndedTrigger of cardId: CardId

/// <summary>Setup failure when creating or rebinding a duel state.</summary>
type SetupError =
    /// <summary>A player's deck does not contain enough cards for the opening hand.</summary>
    | DeckTooSmall of PlayerId * required: int * actual: int
    /// <summary>A board card id could not be rebound to a card with effect hooks.</summary>
    /// <param name="cardId">Card id present on the board without a matching card bundle.</param>
    | MissingCardEffects of cardId: CardId
