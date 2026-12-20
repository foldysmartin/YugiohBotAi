namespace YugiohBot.CardEffects

module internal MonsterDraftSummonImpl =

    open YugiohBot.Board

    open YugiohBot.Duel
    let cannotNormalSummonOrSetLayer (card: Card) : Card =
        { card with
            Effects =
                { card.Effects with
                    canNormalSummon = fun _ -> false
                    canSet = fun _ -> false } }

    // A tribute always frees its own monster zone, so any eligible tribute leaves a zone to summon into.
    let private canSpecialSummonByTributing (card: Card) (filter: Filter) (state: Board.BoardState) : bool =
        match card.Data.info, BoardQueries.findCardLocation state card.Data.id with
        | CardInfo.Monster _, Some (BoardQueries.InHand _) -> filter state |> List.isEmpty |> not
        | _ -> false

    let specialSummonByTributingLayer (filter: Filter) (card: Card) : Card =
        { card with
            Effects =
                { card.Effects with
                    canSpecialSummon = fun state -> canSpecialSummonByTributing card filter state
                    specialSummonTributes = filter } }
