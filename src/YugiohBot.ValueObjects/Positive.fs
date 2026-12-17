namespace YugiohBot.ValueObjects

open System.Numerics

[<Struct>]
type Positive<'T when 'T :> INumber<'T>> = private Positive of 'T

type PositiveError<'T> = NotPositive of actual: 'T

module Positive =
    let tryCreate (value: 'T) : Result<Positive<'T>, PositiveError<'T>> when 'T :> INumber<'T> =
        if 'T.IsNaN value || 'T.op_LessThanOrEqual (value, 'T.Zero) then
            Error(NotPositive value)
        else
            Ok(Positive value)

    let value (Positive positive: Positive<'T>) : 'T when 'T :> INumber<'T> = positive

    let one<'T when 'T :> INumber<'T>> : Positive<'T> = Positive 'T.One

    let add (Positive left: Positive<'T>) (Positive right: Positive<'T>) : Positive<'T> when 'T :> INumber<'T> =
        Positive('T.op_CheckedAddition (left, right))
