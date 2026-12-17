module YugiohBot.Tests.Property.PositiveInvariants

open System
open global.FsCheck
open global.FsCheck.Xunit
open YugiohBot.Board
open YugiohBot.ValueObjects

let private accepted<'T when 'T :> System.Numerics.INumber<'T>> (n: 'T) =
    match Positive.tryCreate n with
    | Ok _ -> true
    | Error _ -> false

[<Property(MaxTest = 200)>]
let ``tryCreate accepts an int only when it is above zero`` (n: int) = accepted n = (n > 0)

[<Property(MaxTest = 200)>]
let ``tryCreate accepts an int64 only when it is above zero`` (n: int64) = accepted n = (n > 0L)

[<Property(MaxTest = 200)>]
let ``tryCreate accepts a decimal only when it is above zero`` (n: decimal) = accepted n = (n > 0m)

[<Property(MaxTest = 200)>]
let ``tryCreate accepts a float only when it is above zero`` (n: float) =
    accepted n = (not (Double.IsNaN n) && n > 0.0)

[<Property>]
let ``tryCreate rejects NaN and reports it`` () =
    match Positive.tryCreate Double.NaN with
    | Error(NotPositive actual) -> Double.IsNaN actual
    | Ok _ -> false

[<Property(MaxTest = 100)>]
let ``tryCreate rejection reports the offered value`` (n: int) =
    match Positive.tryCreate n with
    | Error(NotPositive actual) -> actual = n && n <= 0
    | Ok _ -> n > 0

[<Property(MaxTest = 100)>]
let ``value returns the accepted number`` (n: int) =
    match Positive.tryCreate n with
    | Ok positive -> Positive.value positive = n
    | Error _ -> n <= 0

[<Property(MaxTest = 100)>]
let ``add sums the underlying values`` (a: PositiveInt) (b: PositiveInt) =
    let left = a.Get % 1_000_000 + 1
    let right = b.Get % 1_000_000 + 1

    match Positive.tryCreate left, Positive.tryCreate right with
    | Ok l, Ok r -> Positive.value (Positive.add l r) = left + right
    | _ -> false

[<Property>]
let ``one has value 1`` () = Positive.value Positive.one = 1

[<Property>]
let ``add throws on overflow`` () =
    match Positive.tryCreate Int32.MaxValue with
    | Ok big ->
        try
            Positive.add big Positive.one |> ignore
            false
        with :? OverflowException ->
            true
    | Error _ -> false

[<Property(MaxTest = 100)>]
let ``equality and comparison follow the underlying values`` (a: PositiveInt) (b: PositiveInt) =
    match Positive.tryCreate a.Get, Positive.tryCreate b.Get with
    | Ok l, Ok r -> (l = r) = (a.Get = b.Get) && compare l r = compare a.Get b.Get
    | _ -> false

[<Property(MaxTest = 100)>]
let ``event builders emit nothing for zero and one event for a positive amount`` (n: PositiveInt) =
    let amount = n.Get % 10_000 + 1

    Board.lifePointsLost Player1 0 = []
    && Board.lifePointsGained Player2 0 = []
    && Board.drawn Player1 0 = []
    && List.length (Board.lifePointsLost Player1 amount) = 1
    && List.length (Board.lifePointsGained Player2 amount) = 1
    && List.length (Board.drawn Player1 amount) = 1

[<Property(MaxTest = 100)>]
let ``event builders reject a negative amount`` (n: PositiveInt) =
    let amount = -(n.Get % 10_000 + 1)

    let throwsInvalid build =
        try
            build () |> ignore
            false
        with :? InvalidOperationException ->
            true

    throwsInvalid (fun () -> Board.lifePointsLost Player1 amount)
    && throwsInvalid (fun () -> Board.lifePointsGained Player1 amount)
    && throwsInvalid (fun () -> Board.drawn Player1 amount)
