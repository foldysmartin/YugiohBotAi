/// Seeded random legal play through the public Duel API, shared by the engine-level properties.
module internal YugiohBot.Tests.Property.RandomPlay

open YugiohBot.Duel
open YugiohBot.Tests.StepDefinitions

/// A new duel between two random catalog decks, the deck draw and first player taken from the seed.
/// Returns the generator so a walk can go on drawing from it.
let createSeededRandomDuel (seed: int) : System.Random * DuelState =
    let rng, deck1, deck2 = StepHelpers.buildSeededRandomDecks (abs seed)

    match Duel.createGame rng (StepHelpers.randomFirstPlayer rng) deck1 deck2 with
    | Ok state -> (rng, state)
    | Error error -> failwith $"createGame failed: {error}"

let applyListedAction (state: DuelState) (action: Action) : DuelState =
    match Duel.apply state action with
    | Ok next -> next
    | Error error -> failwith $"Listed action {action} failed: {error}"

/// Every state a random legal walk visits, starting with the given one and ending when the duel is
/// over, no action is listed, or stepsRemaining actions were applied. Fails if the engine rejects an
/// action it listed.
let rec randomLegalWalk (rng: System.Random) (state: DuelState) (stepsRemaining: int) : DuelState list =
    match Duel.actions state with
    | [] -> [ state ]
    | _ when stepsRemaining <= 0 || state.Board.GameOver.IsSome -> [ state ]
    | listed ->
        let action = listed.[rng.Next listed.Length]
        state :: randomLegalWalk rng (applyListedAction state action) (stepsRemaining - 1)
