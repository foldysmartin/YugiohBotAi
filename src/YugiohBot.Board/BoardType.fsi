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
