namespace YugiohBot.Board

type PlayerId =
    | Player1
    | Player2

/// <summary>Total two-player value: both entries always present.</summary>
type PlayerPair<'T> = {
    Player1: 'T
    Player2: 'T
}

/// <summary>Helpers for <see cref="T:YugiohBot.Board.PlayerPair`1"/>.</summary>
module PlayerPair =
    /// <summary>Returns the value for <paramref name="player"/>.</summary>
    let get player (pair: PlayerPair<'T>) =
        match player with
        | Player1 -> pair.Player1
        | Player2 -> pair.Player2

    /// <summary>Maps both entries with the same function.</summary>
    let map (mapping: 'T -> 'U) (pair: PlayerPair<'T>) : PlayerPair<'U> =
        { Player1 = mapping pair.Player1; Player2 = mapping pair.Player2 }

    /// <summary>Maps both entries with a function that also receives the player.</summary>
    let mapByPlayer (mapping: PlayerId -> 'T -> 'U) (pair: PlayerPair<'T>) : PlayerPair<'U> =
        { Player1 = mapping Player1 pair.Player1
          Player2 = mapping Player2 pair.Player2 }

    /// <summary>Lists both entries as (player, value) pairs.</summary>
    let toList (pair: PlayerPair<'T>) : (PlayerId * 'T) list =
        [ Player1, pair.Player1; Player2, pair.Player2 ]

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

type CardData = {
    id: CardId
    info: CardInfo
}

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

type GameEndReason =
    | DeckOut of Loser: PlayerId
    | LifePointsDepleted of Loser: PlayerId

type VisibilityScope =
    | Private of PlayerId
    | Public

type Event =
    | Tributed of cardId: CardId
    | Summoned of cardId: CardId * zone: FieldZone * player: PlayerId
    | SpecialSummoned of cardId: CardId * zone: FieldZone * player: PlayerId * position: Position
    | Set of cardId: CardId * zone: FieldZone * player: PlayerId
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
    | Activated of cardId: CardId * zone: FieldZone * player: PlayerId
    | Resolved of cardId: CardId
    | LifePointsGained of player: PlayerId * amount: int
    | Destroyed of cardId: CardId
    | ReturnedToHand of cardId: CardId
    | ModificationApplied of monsterCardId: CardId * modification: Modification
    | ModificationRemoved of monsterCardId: CardId * sourceCard: CardId
    | TurnEnded
    | Equipped of equipCardId: CardId * monsterCardId: CardId
    | EnterDrawPhase
    | EnterMainPhase1
    | EnterBattlePhaseStart
    | EnterBattleStep
    | EnterBattlePhaseEnd
    | EnterMainPhase2
    | EnterEndPhase
    | EnterStartOfDamageStep of context: AttackContext
    | EnterBeforeDamageCalculation of context: AttackContext
    | EnterDamageCalculation of context: AttackContext * flipped: CardId option
    | EnterAfterDamageCalculation of context: AttackContext * flipped: CardId option * destroyed: CardId[]
    | EnterEndOfDamageStep of context: AttackContext * destroyed: CardId[]
    | GameOver of winner: PlayerId * reason: GameEndReason

type Events = Event list