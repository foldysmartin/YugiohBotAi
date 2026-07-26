namespace YugiohBot.Duel


open YugiohBot.Board
module Duel =
    /// <summary>Creates a new duel from two shuffled decks.</summary>
    /// <param name="rng">Random source for shuffling.</param>
    /// <param name="firstPlayer">Player who takes the first turn.</param>
    /// <param name="player1Deck">First player's deck list.</param>
    /// <param name="player2Deck">Second player's deck list.</param>
    /// <returns>
    /// <c>Ok</c> with initial <see cref="T:YugiohBot.Duel.GameState"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Board.SetupError"/>.
    /// </returns>
    /// <remarks>Delegates to internal game setup.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.Duel.actions(YugiohBot.Duel.GameState)"/>
    /// <seealso cref="M:YugiohBot.Duel.Duel.apply(YugiohBot.Duel.GameState,YugiohBot.Duel.GameAction)"/>
    val createGame: System.Random -> PlayerId -> Card list -> Card list -> Result<GameState, SetupError>

    /// <summary>Lists legal actions for the current duel state.</summary>
    /// <param name="state">Current duel state.</param>
    /// <returns>Available <see cref="T:YugiohBot.Duel.GameAction"/> values for the active player.</returns>
    /// <remarks>Delegates to internal game logic.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.Duel.apply(YugiohBot.Duel.GameState,YugiohBot.Duel.GameAction)"/>
    val actions: GameState -> GameAction list

    /// <summary>Applies a player action and returns the updated duel state.</summary>
    /// <param name="state">Current duel state.</param>
    /// <param name="action">Action chosen by the active player.</param>
    /// <returns>
    /// <c>Ok</c> with updated <see cref="T:YugiohBot.Duel.GameState"/>,
    /// or <c>Error</c> with <see cref="T:YugiohBot.Duel.GameError"/>.
    /// </returns>
    /// <remarks>Delegates to internal game logic.</remarks>
    /// <seealso cref="M:YugiohBot.Duel.Duel.actions(YugiohBot.Duel.GameState)"/>
    val apply: GameState -> GameAction -> Result<GameState, GameError>

    
