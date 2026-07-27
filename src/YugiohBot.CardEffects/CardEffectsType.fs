namespace YugiohBot.CardEffects

open YugiohBot.Board

open YugiohBot.Duel
type Filter = Board.BoardState -> Board.FieldMonster list

type EquipFilter = Board.BoardState -> Board.FieldSpellTrap list

type FieldTargetFilter = Board.BoardState -> CardId -> CardId list

type Buff =
    | IncreaseAttack of amount: int
    | IncreaseDefense of amount: int
    | DecreaseAttack of amount: int
    | DecreaseDefense of amount: int
