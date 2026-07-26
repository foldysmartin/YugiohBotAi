namespace YugiohBot.CardEffects

open YugiohBot.Board

open YugiohBot.Duel
module Trap =

    module Normal =
        [<NoEquality; NoComparison>]
        type T = private Normal of TrapBuilderImpl.Draft

        let create (name: string) : T =
            TrapBuilderImpl.normal name |> Normal

        let withDamagePerOpponentMonster (damagePerMonster: int) (draft: T) : T =
            let (Normal inner) = draft
            TrapBuilderImpl.damagePerOpponentMonster damagePerMonster inner |> Normal

        let build (draft: T) : Card =
            let (Normal inner) = draft
            TrapBuilderImpl.build inner
