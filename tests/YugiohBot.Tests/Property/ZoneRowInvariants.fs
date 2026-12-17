module YugiohBot.Tests.Property.ZoneRowInvariants

open global.FsCheck.Xunit
open YugiohBot.Board

/// ZoneRow is the fixed five-slot row used for monster and spell/trap zones: its width is checked
/// once at construction, and every index outside 0-4 is a typed error rather than an exception.
type private Slots = int option * int option * int option * int option * int option

let private slotList ((a, b, c, d, e): Slots) : int option list = [ a; b; c; d; e ]

let private rowOf (slots: Slots) : ZoneRow<int> =
    match ZoneRow.ofList (slotList slots) with
    | Ok row -> row
    | Error error -> failwithf "Five slots must build a row, got %A" error

let private occupants (slots: Slots) : int list = slotList slots |> List.choose id

[<Property(MaxTest = 100)>]
let ``ofList succeeds only for length five`` (slots: int option list) =
    match ZoneRow.ofList slots with
    | Ok row -> List.length slots = 5 && ZoneRow.toList row = slots
    | Error error -> List.length slots <> 5 && error = InvalidZoneRowLength(List.length slots)

[<Property(MaxTest = 100)>]
let ``item and updateAt reject indices outside 0 to 4`` (slots: Slots) (index: int) (value: int option) =
    let row = rowOf slots

    index >= 0 && index <= 4
    || (ZoneRow.item index row = Error(InvalidZoneIndex index)
        && ZoneRow.updateAt index value row = Error(InvalidZoneIndex index))

[<Property(MaxTest = 200)>]
let ``updateAt reads back and leaves other slots unchanged`` (slots: Slots) (index: byte) (value: int option) =
    let index = int index % 5
    let row = rowOf slots

    match ZoneRow.updateAt index value row with
    | Error _ -> false
    | Ok updated ->
        ZoneRow.item index updated = Ok value
        && ZoneRow.toList updated
           |> List.indexed
           |> List.forall (fun (slotIndex, slot) -> slotIndex = index || slot = (slotList slots)[slotIndex])

[<Property(MaxTest = 100)>]
let ``map preserves empty slots and maps occupants`` (slots: Slots) (offset: int) =
    let mapped = rowOf slots |> ZoneRow.map (fun value -> value + offset)

    ZoneRow.toList mapped = (slotList slots |> List.map (Option.map (fun value -> value + offset)))

[<Property(MaxTest = 100)>]
let ``indexed lists the occupants with their indices and emptyIndices is the complement`` (slots: Slots) =
    let row = rowOf slots
    let expected = slotList slots |> List.indexed |> List.choose (fun (i, slot) -> slot |> Option.map (fun v -> i, v))
    let occupiedIndices = ZoneRow.indexed row |> List.map fst

    ZoneRow.indexed row = expected
    && ZoneRow.emptyIndices row = ([ 0..4 ] |> List.filter (fun i -> not (List.contains i occupiedIndices)))

[<Property(MaxTest = 100)>]
let ``choose tryPick tryFind exists and forall agree with List over the occupants`` (slots: Slots) =
    let row = rowOf slots
    let values = occupants slots
    let chooser value = if value % 2 = 0 then Some(value * 3) else None
    let isPositive value = value > 0

    ZoneRow.choose chooser row = List.choose chooser values
    && ZoneRow.tryPick chooser row = List.tryPick chooser values
    && ZoneRow.tryFind isPositive row = List.tryFind isPositive values
    && ZoneRow.exists isPositive row = List.exists isPositive values
    && ZoneRow.forall isPositive row = List.forall isPositive values

[<Property(MaxTest = 100)>]
let ``empty has five empty slots and toList of ofList is the input`` (slots: Slots) =
    ZoneRow.toList (ZoneRow.empty<int>) = List.replicate 5 None
    && (ZoneRow.ofList (slotList slots) |> Result.map ZoneRow.toList) = Ok(slotList slots)

[<Property(MaxTest = 100)>]
let ``rows with equal slots are equal`` (slots: Slots) =
    rowOf slots = rowOf slots
