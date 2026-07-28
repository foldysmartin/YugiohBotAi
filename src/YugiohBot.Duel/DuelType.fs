namespace YugiohBot.Duel

open YugiohBot.Board

type Action =
    | NormalSummon of handCardId: CardId
    | Set of handCardId: CardId
    | SelectTarget of target: Target
    | FlipSummon of cardId: CardId
    | ChangePosition of cardId: CardId
    | EnterBattlePhase
    | EnterMainPhase2
    | EnterEndPhase
    | Attack of attackerCardId: CardId * target: AttackTarget
    | Activate of cardId: CardId
    | SpecialSummon of handCardId: CardId
    | SelectSummonPosition of position: Position
    | Pass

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
    | CannotActivate of cardId: CardId
    | NoEmptySpellTrapZone
    | SpellTrapZoneOccupied of zoneIndex: int
    | SpellTrapZoneEmpty of zoneIndex: int
    | CardNotFaceDown of cardId: CardId
    | CardAlreadyFaceUp of cardId: CardId
    | InvalidSelectTarget of target: Target
    | BoardApply of error: Board.BoardError
    | IllegalTurnEndedTrigger of cardId: CardId

type SetupError =
    | DeckTooSmall of PlayerId * required: int * actual: int
    | MissingCardEffects of cardId: CardId
