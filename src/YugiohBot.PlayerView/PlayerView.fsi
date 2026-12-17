namespace YugiohBot.PlayerView

open YugiohBot.Board
open YugiohBot.Duel

/// <summary>Redaction of a <see cref="T:YugiohBot.Duel.DuelState"/> into a <see cref="T:YugiohBot.PlayerView.PlayerState"/>.</summary>
module PlayerView =
    /// <summary>Redacts a duel state into the view one player may observe.</summary>
    /// <param name="viewer">The player whose view to build.</param>
    /// <param name="state">The full duel state.</param>
    /// <returns>Everything <paramref name="viewer"/> may observe, and nothing else.</returns>
    /// <remarks>
    /// Pure and total. Hidden card data is replaced by counts or face-down markers, never sampled.
    /// Deck order is never exposed; a pending look exposes the looked cards to their owner only.
    /// Pending resolutions, chain closures, effect hooks and the answering player are never exposed.
    /// Delegates to internal projection helpers.
    /// </remarks>
    /// <seealso cref="T:YugiohBot.PlayerView.PlayerState"/>
    /// <seealso cref="T:YugiohBot.PlayerView.PlayerEvent"/>
    val project: viewer: PlayerId -> state: DuelState -> PlayerState
