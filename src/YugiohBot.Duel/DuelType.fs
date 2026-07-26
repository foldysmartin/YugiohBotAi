namespace YugiohBot.Duel

open YugiohBot.Board

type GameAction =
    | NormalSummon of handCardId: CardId
    | Set of handCardId: CardId
    | SelectTarget of target: Target
    | FlipSummon of cardId: CardId
    | ChangePosition of cardId: CardId
    | ChangePhase of phase: Phase
    | Attack of attackerCardId: CardId * target: AttackTarget
    | Activate of cardId: CardId
    | SpecialSummon of handCardId: CardId
    | SelectSummonPosition of position: Position
    | Pass

type GameEvent =
    | Tributed of cardId: CardId
    | Summoned of cardId: CardId * zoneIndex: int
    | SpecialSummoned of cardId: CardId * zoneIndex: int * position: Position
    | Set of cardId: CardId * zoneIndex: int
    | FlipSummoned of cardId: CardId
    | Flipped of cardId: CardId
    | ChangedPosition of cardId: CardId
    | DeclaredAttack of attackerCardId: CardId * target: AttackTarget
    | LifePointsLost of player: PlayerId * amount: int
    | LookedAtDeck of player: PlayerId * cardIds: CardId list * sourceCardId: CardId
    | PlacedOnDeckTop of cardId: CardId
    | Drawn of player: PlayerId * count: int
    | Revealed of cardId: CardId
    | Unrevealed of cardId: CardId
    | Activated of cardId: CardId
    | SpellTrapSet of cardId: CardId * spellTrapZoneIndex: int * position: SpellTrapPosition
    | FieldSpellSet of cardId: CardId * position: SpellTrapPosition
    | LifePointsGained of player: PlayerId * amount: int
    | Destroyed of cardId: CardId
    | ReturnedToHand of cardId: CardId
    | ModificationApplied of monsterCardId: CardId * modification: Modification
    | ModificationRemoved of monsterCardId: CardId * sourceCard: CardId
    | TurnEnded
    | Equipped of equipCardId: CardId * monsterCardId: CardId
    | PhaseChanged of phase: Phase
    | GameOver of winner: PlayerId * reason: GameEndReason

type Events = GameEvent list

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
    | CannotActivate of cardId: CardId
    | NoEmptySpellTrapZone
    | SpellTrapZoneOccupied of zoneIndex: int
    | SpellTrapZoneEmpty of zoneIndex: int
    | CardNotFaceDown of cardId: CardId
    | CardAlreadyFaceUp of cardId: CardId
    | InvalidSelectTarget of target: Target
