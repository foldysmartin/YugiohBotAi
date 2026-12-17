namespace YugiohBot.MctsPlayer

open YugiohBot.Board
open YugiohBot.PlayerView

module MctsPlayer =
    let evaluate (viewer: PlayerId) (observation: PlayerState) : Reward =
        match observation.GameOver with
        | Some(winner, _) when winner = viewer -> Reward.win
        | Some _ -> Reward.loss
        | None -> Reward.ofScore MctsPlayerInternal.defaultWeights.Scale (MctsPlayerInternal.rawScore MctsPlayerInternal.defaultWeights viewer observation)
