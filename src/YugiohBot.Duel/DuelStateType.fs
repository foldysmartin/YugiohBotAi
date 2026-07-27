namespace YugiohBot.Duel

open YugiohBot.Board

[<NoEquality; NoComparison>]
type DuelState = {
    Board: Board.BoardState
    EventHistory: Events
    AnsweringPlayer: PlayerId
    PendingResolution: PendingResolution option
    Chain: Chain
    Effects: Map<CardId, CardEffects>
}
