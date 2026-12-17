namespace YugiohBot.MctsPlayer

open YugiohBot.Board
open YugiohBot.PlayerView

module internal MctsPlayerInternal =

    /// Tuning coefficients of the leaf heuristic; not acceptance criteria.
    type HeuristicWeights = {
        LifePoints: float
        BoardAttack: float
        CardAdvantage: float
        NormalSummon: float
        Scale: float
    }

    let defaultWeights = {
        LifePoints = 1.0
        BoardAttack = 1.0
        CardAdvantage = 1.0
        NormalSummon = 1.0
        Scale = 1000.0
    }

    let opponentOf =
        function
        | Player1 -> Player2
        | Player2 -> Player1

    let private viewerFaceUpAttack (monster: ViewerMonster) =
        match monster with
        | ViewerMonster.FaceUp(attack = attack) -> Some attack
        | ViewerMonster.Set _ -> None

    let private opponentFaceUpAttack (monster: OpponentMonster) =
        match monster with
        | OpponentMonster.FaceUp(attack = attack) -> Some attack
        | OpponentMonster.FaceDown
        | OpponentMonster.Revealed _ -> None

    let private viewerBoardAttack (observation: PlayerState) =
        observation.ViewerZones.MonsterZones |> ZoneRow.choose viewerFaceUpAttack |> List.sum

    let private opponentBoardAttack (observation: PlayerState) =
        observation.OpponentZones.MonsterZones |> ZoneRow.choose opponentFaceUpAttack |> List.sum

    let private viewerCardAdvantage (observation: PlayerState) =
        observation.ViewerZones.Hand.Length + observation.ViewerZones.Graveyard.Length

    let private opponentCardAdvantage (observation: PlayerState) =
        observation.OpponentZones.Hand.Count + observation.OpponentZones.Graveyard.Length

    /// Weighted advantage of the observation's viewer over the opponent.
    let rawScore (weights: HeuristicWeights) (viewer: PlayerId) (observation: PlayerState) : float =
        let lifePointLead = PlayerPair.get viewer observation.LifePoints - PlayerPair.get (opponentOf viewer) observation.LifePoints
        let attackLead = viewerBoardAttack observation - opponentBoardAttack observation
        let cardLead = viewerCardAdvantage observation - opponentCardAdvantage observation
        let normalSummon = if PlayerPair.get viewer observation.NormalSummonAvailable then 1.0 else 0.0

        weights.LifePoints * float lifePointLead
        + weights.BoardAttack * float attackLead
        + weights.CardAdvantage * float cardLead
        + weights.NormalSummon * normalSummon

    /// Bounded score of an observation for the viewer; the body of MctsPlayer.evaluate.
    let evaluate (viewer: PlayerId) (observation: PlayerState) : Reward =
        match observation.GameOver with
        | Some(winner, _) when winner = viewer -> Reward.win
        | Some _ -> Reward.loss
        | None -> Reward.ofScore defaultWeights.Scale (rawScore defaultWeights viewer observation)
