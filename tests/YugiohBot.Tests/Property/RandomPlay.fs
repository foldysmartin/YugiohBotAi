/// Seeded random legal play through the public Duel API, shared by the engine-level properties.
module internal YugiohBot.Tests.Property.RandomPlay

open YugiohBot.Duel

let applyListedAction (state: DuelState) (action: Action) : DuelState =
    match Duel.apply state action with
    | Ok next -> next
    | Error error -> failwith $"Listed action {action} failed: {error}"

/// Every state a random legal walk visits, starting with the given one. The walk stops when the
/// duel is over, when no action is listed, or after stepsRemaining actions.
let rec randomLegalWalk (rng: System.Random) (state: DuelState) (stepsRemaining: int) : DuelState list =
    match Duel.actions state with
    | [] -> [ state ]
    | _ when stepsRemaining <= 0 || state.Board.GameOver.IsSome -> [ state ]
    | listed ->
        let action = listed.[rng.Next listed.Length]
        state :: randomLegalWalk rng (applyListedAction state action) (stepsRemaining - 1)

/// The state a random legal walk ends on.
let walkRandomLegal (rng: System.Random) (state: DuelState) (stepsRemaining: int) : DuelState =
    randomLegalWalk rng state stepsRemaining |> List.last
