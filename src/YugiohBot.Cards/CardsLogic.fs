namespace YugiohBot.Cards

open YugiohBot.CardEffects
open YugiohBot.Duel
open YugiohBot.Shuffle

module internal CardsLogic =

    let private deckSize = 40
    let private maxCopies = 3

    let instantiate (definition: CardDefinition) : Card =
        match definition with
        | CardDefinition.Monster monster ->
            let baseCard =
                CardEffects.monsterCard
                    monster.Name
                    monster.Attack
                    monster.Defense
                    monster.Level
                    monster.MonsterType
                    monster.Attribute

            match monster.Key with
            | "BigEye" -> { baseCard with resolveFlip = CardEffects.lookReorderResolveFlip 5 }
            | _ -> baseCard
        | CardDefinition.Spell spell ->
            match spell.Key with
            | "BlueMedicine" -> CardEffects.blueMedicineCard ()
            | "MooyanCurry" -> CardEffects.mooyanCurryCard ()
            | "ShieldAndSword" -> CardEffects.shieldAndSwordCard ()
            | "MachineConversionFactory" -> SpellDefinitions.machineConversionFactory ()
            | "Forest" -> SpellDefinitions.forest ()
            | "Wasteland" -> SpellDefinitions.wasteland ()
            | "PowerOfKaishin" -> SpellDefinitions.powerOfKaishin ()
            | "RaiseBodyHeat" -> SpellDefinitions.raiseBodyHeat ()
            | "SilverBowAndArrow" -> SpellDefinitions.silverBowAndArrow ()
            | "SwordOfDarkDestruction" -> SpellDefinitions.swordOfDarkDestruction ()
            | _ -> failwith $"Unknown spell definition key: {spell.Key}"

    let validateEntries (entries: CardDefinition list) : Result<unit, DeckError> =
        let actual = entries.Length

        if actual <> deckSize then
            Error (WrongSize (deckSize, actual))
        else
            match
                entries
                |> List.countBy CardDefinition.key
                |> List.tryFind (fun (_, count) -> count > maxCopies)
            with
            | Some (key, count) -> Error (TooManyCopies (key, count))
            | None -> Ok ()

    let build (definitions: CardDefinition list) : Result<Card list, DeckError> =
        validateEntries definitions
        |> Result.map (fun () -> List.map instantiate definitions)

    let buildRandom (rng: System.Random) (pool: CardDefinition list) : Result<Card list, DeckError> =
        if List.isEmpty pool then
            Error EmptyCardPool
        else
            let expanded =
                pool
                |> List.collect (fun definition -> List.init maxCopies (fun _ -> definition))

            let selected =
                Shuffle.shuffle rng expanded
                |> List.take deckSize

            selected
            |> List.map instantiate
            |> Ok
