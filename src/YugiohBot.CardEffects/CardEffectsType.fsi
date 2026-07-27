namespace YugiohBot.CardEffects

open YugiohBot.Board

open YugiohBot.Duel
/// <summary>
/// Selects field monsters from a <see cref="T:YugiohBot.Board.Board.BoardState"/> for buffs, hand-equip targets, and tribute conditions.
/// </summary>
/// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
/// <seealso cref="T:YugiohBot.Board.Board.FieldMonster"/>
/// <seealso cref="M:YugiohBot.CardEffects.Spell.Field.withBuff(YugiohBot.CardEffects.Filter,YugiohBot.CardEffects.Buff,YugiohBot.CardEffects.Spell.Field.T)"/>
/// <seealso cref="M:YugiohBot.CardEffects.Spell.Equip.withBuff(YugiohBot.CardEffects.Filter,YugiohBot.CardEffects.Buff,YugiohBot.CardEffects.Spell.Equip.T)"/>
/// <seealso cref="M:YugiohBot.CardEffects.Monster.withBuff(YugiohBot.CardEffects.Filter,YugiohBot.CardEffects.Buff,YugiohBot.CardEffects.Monster.T)"/>
type Filter = Board.BoardState -> Board.FieldMonster list

/// <summary>
/// Selects spell/trap zone occupants from a <see cref="T:YugiohBot.Board.Board.BoardState"/> for equip attachment predicates.
/// </summary>
/// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
/// <seealso cref="T:YugiohBot.Board.Board.FieldSpellTrap"/>
/// <seealso cref="M:YugiohBot.CardEffects.Filters.hasEquip(YugiohBot.CardEffects.EquipFilter)"/>
type EquipFilter = Board.BoardState -> Board.FieldSpellTrap list

/// <summary>
/// Selects legal field targets (monster and/or spell/trap zones) for matching effect factories.
/// </summary>
/// <remarks>
/// Given the current <see cref="T:YugiohBot.Board.Board.BoardState"/> and effect-source <see cref="T:YugiohBot.Board.CardId"/>,
/// returns the list of legal target card ids. Atoms that do not need the source ignore that argument.
/// </remarks>
/// <seealso cref="T:YugiohBot.Board.Board.BoardState"/>
/// <seealso cref="T:YugiohBot.Board.CardId"/>
/// <seealso cref="P:YugiohBot.CardEffects.Filters.opponentMonster"/>
/// <seealso cref="P:YugiohBot.CardEffects.Filters.monster"/>
/// <seealso cref="M:YugiohBot.CardEffects.Targeting.destroyOneMatching(Microsoft.FSharp.Core.FSharpOption{YugiohBot.CardEffects.FieldTargetFilter},YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Board.CardId,YugiohBot.Board.Board.BoardState)"/>
/// <seealso cref="M:YugiohBot.CardEffects.Targeting.returnOneMatching(YugiohBot.CardEffects.FieldTargetFilter,YugiohBot.Board.CardId,YugiohBot.Board.Board.BoardState)"/>
type FieldTargetFilter = Board.BoardState -> CardId -> CardId list

/// <summary>Stat modification applied by a buff layer to filtered monsters.</summary>
/// <seealso cref="M:YugiohBot.CardEffects.Spell.Field.withBuff(YugiohBot.CardEffects.Filter,YugiohBot.CardEffects.Buff,YugiohBot.CardEffects.Spell.Field.T)"/>
/// <seealso cref="M:YugiohBot.CardEffects.Spell.Equip.withBuff(YugiohBot.CardEffects.Filter,YugiohBot.CardEffects.Buff,YugiohBot.CardEffects.Spell.Equip.T)"/>
/// <seealso cref="M:YugiohBot.CardEffects.Monster.withBuff(YugiohBot.CardEffects.Filter,YugiohBot.CardEffects.Buff,YugiohBot.CardEffects.Monster.T)"/>
type Buff =
    | IncreaseAttack of amount: int
    | IncreaseDefense of amount: int
    | DecreaseAttack of amount: int
    | DecreaseDefense of amount: int
