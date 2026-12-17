namespace YugiohBot.Board

open YugiohBot.ValueObjects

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

    /// <summary>Replaces the value for <paramref name="player"/>; the other entry is unchanged.</summary>
    let set player (value: 'T) (pair: PlayerPair<'T>) : PlayerPair<'T> =
        match player with
        | Player1 -> { pair with Player1 = value }
        | Player2 -> { pair with Player2 = value }

    /// <summary>Applies <paramref name="mapping"/> to the value for <paramref name="player"/> only.</summary>
    let update player (mapping: 'T -> 'T) (pair: PlayerPair<'T>) : PlayerPair<'T> =
        set player (mapping (get player pair)) pair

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

type BoardError =
    | CardNotInHand of cardId: CardId * player: PlayerId
    | CardNotOnField of cardId: CardId
    | InvalidZoneKind of zone: FieldZone
    | ZoneOccupied of zone: FieldZone * player: PlayerId
    | InvalidZoneIndex of zoneIndex: int
    | InvalidZoneRowLength of actual: int
    | VisibilityCardMissing of cardId: CardId
    | DeckLookInvalid of player: PlayerId * requested: int * available: int
    | VisibilityScopeInvalid of cardId: CardId
    | VisibilityUpdateFailed of cardId: CardId

type ZoneRow<'T> = private ZoneRow of 'T option list

module ZoneRow =
    [<Literal>]
    let private width = 5

    let empty<'T> : ZoneRow<'T> = ZoneRow(List.replicate width None)

    let ofList (slots: 'T option list) : Result<ZoneRow<'T>, BoardError> =
        match List.length slots with
        | length when length = width -> Ok(ZoneRow slots)
        | length -> Error(InvalidZoneRowLength length)

    let toList (ZoneRow slots: ZoneRow<'T>) : 'T option list = slots

    let item (index: int) (ZoneRow slots: ZoneRow<'T>) : Result<'T option, BoardError> =
        if index >= 0 && index < width then
            Ok(List.item index slots)
        else
            Error(InvalidZoneIndex index)

    let updateAt (index: int) (slot: 'T option) (ZoneRow slots: ZoneRow<'T>) : Result<ZoneRow<'T>, BoardError> =
        if index >= 0 && index < width then
            Ok(ZoneRow(List.updateAt index slot slots))
        else
            Error(InvalidZoneIndex index)

    let private occupants (ZoneRow slots: ZoneRow<'T>) : 'T list = List.choose id slots

    let map (mapping: 'T -> 'U) (ZoneRow slots: ZoneRow<'T>) : ZoneRow<'U> =
        ZoneRow(List.map (Option.map mapping) slots)

    let indexed (ZoneRow slots: ZoneRow<'T>) : (int * 'T) list =
        slots |> List.indexed |> List.choose (fun (index, slot) -> slot |> Option.map (fun occupant -> index, occupant))

    let emptyIndices (ZoneRow slots: ZoneRow<'T>) : int list =
        slots |> List.indexed |> List.filter (snd >> Option.isNone) |> List.map fst

    let choose (chooser: 'T -> 'U option) (row: ZoneRow<'T>) : 'U list = occupants row |> List.choose chooser

    let tryPick (chooser: 'T -> 'U option) (row: ZoneRow<'T>) : 'U option = occupants row |> List.tryPick chooser

    let tryFind (predicate: 'T -> bool) (row: ZoneRow<'T>) : 'T option = occupants row |> List.tryFind predicate

    let exists (predicate: 'T -> bool) (row: ZoneRow<'T>) : bool = occupants row |> List.exists predicate

    let forall (predicate: 'T -> bool) (row: ZoneRow<'T>) : bool = occupants row |> List.forall predicate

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
    | LifePointsLost of player: PlayerId * amount: Positive<int>
    | LookedAtDeck of player: PlayerId * cardIds: CardId list * sourceCardId: CardId
    | PlacedOnDeckTop of cardId: CardId
    | Drawn of player: PlayerId * count: Positive<int>
    | Revealed of cardId: CardId
    | Unrevealed of cardId: CardId
    | Activated of cardId: CardId * zone: FieldZone * player: PlayerId
    | Resolved of cardId: CardId
    | LifePointsGained of player: PlayerId * amount: Positive<int>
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