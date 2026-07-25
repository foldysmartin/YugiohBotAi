namespace YugiohBot.Duel

type PlayerId =
    | Player1
    | Player2

type Position =
    | FaceUpAttack
    | FaceUpDefense
    | FaceDownDefense

type Attribute =
    | Dark
    | Light
    | Earth
    | Water
    | Fire
    | Wind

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

type SpellType =
    | Normal
    | Field
    | Equip

type TrapType =
    | Normal

type SpellTrapPosition =
    | FaceDown
    | FaceUp

type FieldZone =
    | MonsterZone of index: int
    | SpellTrapZone of index: int
    | FieldSpellZone

type CardId = System.Guid

type Modification =
    | AttackIncrease of amount: int * sourceCard: CardId
    | AttackDecrease of amount: int * sourceCard: CardId
    | DefenseIncrease of amount: int * sourceCard: CardId
    | DefenseDecrease of amount: int * sourceCard: CardId
    | SwapAttackAndDefense of sourceCard: CardId
    | OriginalAttackDefense of attack: int * defense: int * sourceCard: CardId

type CardInfo =
    | Monster of
        name: string * attack: int * defense: int * level: int * monsterType: MonsterType * attribute: Attribute
    | Spell of name: string * spellType: SpellType
    | Trap of name: string * trapType: TrapType

type AttackTarget =
    | Monster of defenderCardId: CardId
    | Direct

type DamageTiming =
    | Start
    | BeforeDamageCalculation
    | DamageCalculation of flipped: CardId option
    | AfterDamageCalculation of flipped: CardId option * destroyed: CardId[]
    | End of destroyed: CardId[]

type AttackContext = {
    attackerId: CardId
    target: AttackTarget
}

type BattleStep =
    | Start
    | Battle
    | Damage of context: AttackContext * timing: DamageTiming
    | End

type Phase =
    | DrawPhase
    | StandbyPhase
    | MainPhase1
    | BattlePhase of BattleStep
    | MainPhase2
    | EndPhase

type Target =
    | Card of cardId: CardId
    | Player of player: PlayerId
    | MonsterZone of zoneIndex: int
    | SpellTrapZone of zoneIndex: int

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

type GameEndReason =
    | DeckOut of Loser: PlayerId
    | LifePointsDepleted of Loser: PlayerId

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
    | CardNotOnField of cardId: CardId
    | CannotActivate of cardId: CardId
    | NoEmptySpellTrapZone
    | SpellTrapZoneOccupied of zoneIndex: int
    | SpellTrapZoneEmpty of zoneIndex: int
    | CardNotFaceDown of cardId: CardId
    | CardAlreadyFaceUp of cardId: CardId
    | InvalidSelectTarget of target: Target

type SetupError =
    | DeckTooSmall of PlayerId * required: int * actual: int
