module YugiohBot.Tests.Property.MctsPlayerInvariants

open global.FsCheck.Xunit
open YugiohBot.Board
open YugiohBot.Duel
open YugiohBot.MctsPlayer
open YugiohBot.PlayerView
open YugiohBot.Tests.StepDefinitions

/// Observations of engine-produced states by both players.
module private Observed =
    let private walkLength = 150

    let views (seed: int) : (PlayerId * PlayerState) list =
        let rng, start = RandomPlay.createSeededRandomDuel seed

        RandomPlay.randomLegalWalk rng start walkLength
        |> List.collect (fun state -> [ Player1; Player2 ] |> List.map (fun viewer -> viewer, PlayerView.project viewer state))

    let holdsForAll (check: PlayerId -> PlayerState -> bool) (seed: int) =
        views seed |> List.forall (fun (viewer, view) -> check viewer view)

    let endedWith (winner: PlayerId) (view: PlayerState) : PlayerState =
        { view with GameOver = Some(winner, GameEndReason.LifePointsDepleted(StepHelpers.opponentOf winner)) }

[<Property(MaxTest = 30)>]
let ``an ongoing duel scores strictly between loss and win`` (seed: int) =
    seed
    |> Observed.holdsForAll (fun viewer view ->
        let reward = MctsPlayer.evaluate viewer { view with GameOver = None } |> Reward.value
        -1.0 < reward && reward < 1.0)

[<Property(MaxTest = 30)>]
let ``the winner scores 1 and the loser scores -1`` (seed: int) =
    seed
    |> Observed.holdsForAll (fun viewer view ->
        let opponent = StepHelpers.opponentOf viewer
        let won = Observed.endedWith viewer view
        let lost = Observed.endedWith opponent view

        Reward.value (MctsPlayer.evaluate viewer won) = 1.0
        && Reward.value (MctsPlayer.evaluate viewer lost) = -1.0)

[<Property(MaxTest = 30)>]
let ``evaluate is deterministic`` (seed: int) =
    seed
    |> Observed.holdsForAll (fun viewer view ->
        MctsPlayer.evaluate viewer view = MctsPlayer.evaluate viewer view)

[<Property(MaxTest = 30)>]
let ``more viewer life points score higher, everything else equal`` (seed: int) (extraLifePoints: FsCheck.PositiveInt) =
    seed
    |> Observed.holdsForAll (fun viewer view ->
        let ongoing = { view with GameOver = None }

        let ahead =
            { ongoing with LifePoints = PlayerPair.update viewer ((+) extraLifePoints.Get) ongoing.LifePoints }

        Reward.value (MctsPlayer.evaluate viewer ahead) >= Reward.value (MctsPlayer.evaluate viewer ongoing))

[<Property(MaxTest = 30)>]
let ``a life point lead scores strictly higher than the same board without it`` (seed: int) =
    seed
    |> Observed.holdsForAll (fun viewer view ->
        let level = { view with GameOver = None; LifePoints = PlayerPair.map (fun _ -> 4000) view.LifePoints }
        let ahead = { level with LifePoints = PlayerPair.update viewer ((+) 100) level.LifePoints }

        Reward.value (MctsPlayer.evaluate viewer ahead) > Reward.value (MctsPlayer.evaluate viewer level))
