namespace YugiohBot.Duel


open YugiohBot.Board
module Duel =
    /// <summary>Creates a new duel from two shuffled decks.</summary>
    /// <param name="rng">Random source for shuffling.</param>
    /// <param name="firstPlayer">Player who takes the first turn.</param>
    /// <param name="player1Deck">First player's deck list.</param>
    /// <param name="player2Deck">Second player's deck list.</param>
    /// <returns>
    /// <c>Ok</c> with initial <see cref="T:YugiohBot.Duel.DuelState"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.SetupError"/>.
    /// </returns>
    /// <remarks>Delegates to internal game setup.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.Duel.actions(YugiohBot.Duel.DuelState)"/>
    /// <seealso cref="M:YugiohBot.Duel.Duel.apply(YugiohBot.Duel.DuelState,YugiohBot.Duel.GameAction)"/>
    val createGame: System.Random -> PlayerId -> Card list -> Card list -> Result<DuelState, SetupError>

    /// <summary>Rebinds card effect bundles onto an existing in-progress duel board.</summary>
    /// <param name="rng">Random source (kept for API parity; not used).</param>
    /// <param name="player1Cards">Player 1 card bundles available for rebinding.</param>
    /// <param name="player2Cards">Player 2 card bundles available for rebinding.</param>
    /// <param name="state">Existing duel state whose board layout is preserved.</param>
    /// <returns>
    /// <c>Ok</c> with rebound <see cref="T:YugiohBot.Duel.DuelState"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.SetupError"/>.
    /// </returns>
    /// <remarks>Does not shuffle, move cards, or clear event history.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.Duel.createGame(System.Random,YugiohBot.Board.PlayerId,YugiohBot.Duel.Card list,YugiohBot.Duel.Card list)"/>
    val createOnGoingGame: System.Random -> Card list -> Card list -> DuelState -> Result<DuelState, SetupError>

    /// <summary>Lists legal actions for the current duel state.</summary>
    /// <param name="state">Current duel state.</param>
    /// <returns>Available <see cref="T:YugiohBot.Duel.GameAction"/> values for the answering player.</returns>
    /// <remarks>Delegates to internal game logic.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.Duel.apply(YugiohBot.Duel.DuelState,YugiohBot.Duel.GameAction)"/>
    val actions: DuelState -> GameAction list

    /// <summary>Applies a player action and returns the updated duel state.</summary>
    /// <param name="state">Current duel state.</param>
    /// <param name="action">Action chosen by the answering player.</param>
    /// <returns>
    /// <c>Ok</c> with updated <see cref="T:YugiohBot.Duel.DuelState"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// </returns>
    /// <remarks>Delegates to internal game logic.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.Duel.actions(YugiohBot.Duel.DuelState)"/>
    val apply: DuelState -> GameAction -> Result<DuelState, GameError>

    /// <summary>Returns the player who may act on chained or pending choices.</summary>
    /// <param name="state">Current duel state.</param>
    /// <returns>The <see cref="T:YugiohBot.Board.PlayerId"/> of the answering player.</returns>
    /// <remarks>Delegates to internal duel state access.</remarks>
    /// <seealso cref="T:YugiohBot.Duel.DuelState"/>
    /// <seealso cref="P:YugiohBot.Board.Board.BoardState.PlayerTurn"/>
    val answeringPlayer: DuelState -> PlayerId
