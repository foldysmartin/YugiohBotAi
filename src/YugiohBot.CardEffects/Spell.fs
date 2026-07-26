namespace YugiohBot.CardEffects

open YugiohBot.Board

open YugiohBot.Duel
module Spell =

    module Normal =
        [<NoEquality; NoComparison>]
        type T = private Normal of SpellBuilderImpl.Draft

        let create (name: string) : T =
            SpellBuilderImpl.normal name |> Normal

        let withLifeGainActivePlayer (amount: int) (draft: T) : T =
            let (Normal inner) = draft
            SpellBuilderImpl.lifeGainActivePlayer amount inner |> Normal

        let withLifeGainSelectedPlayer (amount: int) (draft: T) : T =
            let (Normal inner) = draft
            SpellBuilderImpl.lifeGainSelectedPlayer amount inner |> Normal

        let withSwapAttackDefense (draft: T) : T =
            let (Normal inner) = draft
            SpellBuilderImpl.swapAttackDefense inner |> Normal

        let build (draft: T) : Card =
            let (Normal inner) = draft
            SpellBuilderImpl.build inner

    module Field =
        [<NoEquality; NoComparison>]
        type T = private Field of SpellBuilderImpl.Draft

        let create (name: string) : T =
            SpellBuilderImpl.field name |> Field

        let withBuff (filter: Filter) (buff: Buff) (draft: T) : T =
            let (Field inner) = draft
            SpellBuilderImpl.buff filter buff inner |> Field

        let build (draft: T) : Card =
            let (Field inner) = draft
            SpellBuilderImpl.build inner

    module Equip =
        [<NoEquality; NoComparison>]
        type T = private Equip of SpellBuilderImpl.Draft

        let create (name: string) : T =
            SpellBuilderImpl.equip name |> Equip

        let withBuff (filter: Filter) (buff: Buff) (draft: T) : T =
            let (Equip inner) = draft
            SpellBuilderImpl.buff filter buff inner |> Equip

        let build (draft: T) : Card =
            let (Equip inner) = draft
            SpellBuilderImpl.build inner

