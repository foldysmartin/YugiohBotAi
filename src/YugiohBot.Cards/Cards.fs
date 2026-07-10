namespace YugiohBot.Cards

module Cards =
    let all = CardsData.all
    let instantiate definition = CardsLogic.instantiate definition
    let build definitions = CardsLogic.build definitions
    let buildRandom rng pool = CardsLogic.buildRandom rng pool
