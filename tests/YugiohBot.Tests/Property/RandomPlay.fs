/// Seeded random legal play through the public Duel API, shared by the engine-level properties.
module internal YugiohBot.Tests.Property.RandomPlay

open YugiohBot.Duel

let applyListedAction (state: DuelState) (action: Action) : DuelState =
    match Duel.apply state action with
    | Ok next -> next
    | Error error -> failwith $"Listed action {action} failed: {error}"

/// The state a random legal walk ends on: the duel is over, no action is listed, or stepsRemaining
/// actions were applied. Fails if the engine rejects an action it listed.
let rec walkRandomLegal (rng: System.Random) (state: DuelState) (stepsRemaining: int) : DuelState =
    match Duel.actions state with
    | [] -> state
    | _ when stepsRemaining <= 0 || state.Board.GameOver.IsSome -> state
    | listed ->
        let action = listed.[rng.Next listed.Length]
        walkRandomLegal rng (applyListedAction state action) (stepsRemaining - 1)

/// Every state a random legal walk visits, starting with the given one. Unlike walkRandomLegal it
/// also stops, without failing, when the engine rejects an action it listed: some random 40-card
/// duels reach a listed target the engine then refuses (a Man-Eater Bug flipped and destroyed in
/// the same battle may be offered as its own target). Properties about observing states use this
/// so that engine bug does not make them flaky; every state returned was still produced by the engine.
let rec randomLegalWalk (rng: System.Random) (state: DuelState) (stepsRemaining: int) : DuelState list =
    match Duel.actions state with
    | [] -> [ state ]
    | _ when stepsRemaining <= 0 || state.Board.GameOver.IsSome -> [ state ]
    | listed ->
        let action = listed.[rng.Next listed.Length]

        match Duel.apply state action with
        | Ok next -> state :: randomLegalWalk rng next (stepsRemaining - 1)
        | Error _ -> [ state ]
