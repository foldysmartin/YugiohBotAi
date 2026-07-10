namespace YugiohBot.Shuffle

module Shuffle =
    /// <summary>Fisher-Yates shuffle of a list.</summary>
    /// <remarks>Delegates to internal shuffle implementation.</remarks>
    val shuffle : System.Random -> 'a list -> 'a list
