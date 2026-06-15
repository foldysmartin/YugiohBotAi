namespace YugiohBot.CardData

[<AutoOpen>]
module CardData =

    type Card = YugiohBot.Duel.Card
    type CardInfo = YugiohBot.Duel.CardInfo
    type CardId = YugiohBot.Duel.CardId

    let monsterCard = Cards.monsterCard
