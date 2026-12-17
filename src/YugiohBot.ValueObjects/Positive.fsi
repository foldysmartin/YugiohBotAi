namespace YugiohBot.ValueObjects

open System.Numerics

/// <summary>A number greater than zero.</summary>
/// <remarks>Built only through <c>Positive.tryCreate</c>; NaN, zero and negative values are rejected.</remarks>
[<Struct>]
type Positive<'T when 'T :> INumber<'T>> = private Positive of 'T

/// <summary>Why a value could not become a <see cref="T:YugiohBot.ValueObjects.Positive`1"/>.</summary>
type PositiveError<'T> =
    /// <summary>The value was zero, negative, or NaN.</summary>
    | NotPositive of actual: 'T

/// <summary>Construction and arithmetic for <see cref="T:YugiohBot.ValueObjects.Positive`1"/>.</summary>
module Positive =
    /// <summary>Accepts <paramref name="value"/> only when it is greater than zero.</summary>
    val tryCreate: value: 'T -> Result<Positive<'T>, PositiveError<'T>> when 'T :> INumber<'T>

    /// <summary>The underlying number.</summary>
    val value: positive: Positive<'T> -> 'T when 'T :> INumber<'T>

    /// <summary>The positive value one.</summary>
    val one<'T when 'T :> INumber<'T>> : Positive<'T>

    /// <summary>Sum of two positive values; overflow throws <see cref="T:System.OverflowException"/>.</summary>
    val add: left: Positive<'T> -> right: Positive<'T> -> Positive<'T> when 'T :> INumber<'T>
