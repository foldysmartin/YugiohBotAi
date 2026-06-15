module internal StepHelpers

open YugiohBot.Duel
open YugiohBot.CardData

let opponentOf = function
    | Player1 -> Player2
    | Player2 -> Player1

let parsePlayer (name: string) : PlayerId =
    match name.Trim().ToLowerInvariant() with
    | "1" | "player 1" | "player1" -> Player1
    | "2" | "player 2" | "player2" -> Player2
    | _ -> failwith $"Unknown player: {name}"

let parsePlayerOrRole (name: string) (state: GameState) : PlayerId =
    match name.Trim().ToLowerInvariant() with
    | "active player" -> state.ActivePlayer
    | "opponent" -> opponentOf state.ActivePlayer
    | other -> parsePlayer other

let makeDeck (prefix: string) (count: int) : Card list =
    List.init count (fun i -> monsterCard $"{prefix}{i}" 100 100 1)

let deckCount (state: GameState) (player: PlayerId) : int =
    state.Zones.[player].Deck.Length

let handCount (state: GameState) (player: PlayerId) : int =
    state.Zones.[player].Hand.Length

let buildZones (activePlayer: PlayerId) (deck: Card list) (hand: Card list) : Map<PlayerId, PlayerZones> =
    let empty = { Deck = []; Hand = [] }
    let active = { Deck = deck; Hand = hand }

    match activePlayer with
    | Player1 -> Map.ofList [ Player1, active; Player2, empty ]
    | Player2 -> Map.ofList [ Player1, empty; Player2, active ]

let buildDrawPhaseState (player: PlayerId) (deckSize: int) (handSize: int) : GameState =
    {
        ActivePlayer = player
        TurnNumber = 2
        Phase = DrawPhase
        Zones = buildZones player (makeDeck "Deck" deckSize) (makeDeck "Hand" handSize)
        GameOver = None
    }

let buildStandbyGameState () : GameState =
    let deck = makeDeck "Card" 10

    match createGame Player1 deck deck with
    | Ok gameState -> gameState
    | Error e -> failwith $"Expected Ok from createGame, got Error {e}"

let buildGameOverState (winner: PlayerId) : GameState =
    let loser = opponentOf winner

    {
        ActivePlayer = loser
        TurnNumber = 2
        Phase = DrawPhase
        Zones = buildZones loser [] (makeDeck "Hand" 5)
        GameOver = Some (winner, DeckOut loser)
    }
