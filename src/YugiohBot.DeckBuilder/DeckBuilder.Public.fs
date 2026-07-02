namespace YugiohBot.DeckBuilder

open YugiohBot.Catalog
open YugiohBot.Duel

type DeckError =
    | WrongSize of expected: int * actual: int
    | TooManyCopies of catalogKey: string * count: int
    | EmptyCatalog

module internal DeckBuilderLogic =

    let private deckSize = 40
    let private maxCopies = 3

    let fisherYatesShuffle (rng: System.Random) (items: 'a list) : 'a list =
        let arr = items |> List.toArray

        for i in arr.Length - 1 .. -1 .. 1 do
            let j = rng.Next(i + 1)
            let temp = arr.[i]
            arr.[i] <- arr.[j]
            arr.[j] <- temp

        arr |> Array.toList

    /// Validates deck composition by CatalogCard.Key before instantiation.
    /// Empty lists fail with WrongSize (40, 0); EmptyCatalog is reserved for buildRandom on an empty pool.
    let validateEntries (entries: CatalogCard list) : Result<unit, DeckError> =
        let actual = entries.Length

        if actual <> deckSize then
            Error (WrongSize (deckSize, actual))
        else
            match
                entries
                |> List.countBy (fun card -> card.Key)
                |> List.tryFind (fun (_, count) -> count > maxCopies)
            with
            | Some (key, count) -> Error (TooManyCopies (key, count))
            | None -> Ok ()

    let buildRandom (rng: System.Random) (catalog: CatalogCard list) : Result<Card list, DeckError> =
        if List.isEmpty catalog then
            Error EmptyCatalog
        else
            let pool =
                catalog
                |> List.collect (fun card -> List.init maxCopies (fun _ -> card))

            let selected =
                fisherYatesShuffle rng pool
                |> List.take deckSize

            let cards = selected |> List.map Catalog.instantiate
            Ok (fisherYatesShuffle rng cards)

module DeckBuilder =
    let validateEntries = DeckBuilderLogic.validateEntries
    let buildRandom = DeckBuilderLogic.buildRandom
    let shuffle rng cards = DeckBuilderLogic.fisherYatesShuffle rng cards
