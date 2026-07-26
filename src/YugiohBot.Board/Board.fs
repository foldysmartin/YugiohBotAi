namespace YugiohBot.Board

module Board =
    type AdditionalVisibility = {
        card: CardData
        scope: VisibilityScope
    }

    type FieldSpellTrap = {
        Card: CardData
        Position: SpellTrapPosition
        SetOnTurn: int option
        EquippedTo: CardId option
        ActivatedOnTurn: int option
    }

    type FieldMonster = {
        Card: CardData
        Position: Position
        SummonedOnTurn: int
        PositionChangedOnTurn: int option
        AttackedOnTurn: int option
        Modifications: Modification list
    }

    type PlayerZones = {
        Deck: CardData list
        Hand: CardData list
        MonsterZones: FieldMonster option list
        SpellTrapZones: FieldSpellTrap option list
        FieldZone: FieldSpellTrap option
        Graveyard: CardData list
        NormalSummonOnTurn: int option
    }

    type BoardState = {
        PlayerTurn: PlayerId
        TurnNumber: int
        Phase: Phase
        Zones: Map<PlayerId, PlayerZones>
        LifePoints: Map<PlayerId, int>
        GameOver: (PlayerId * GameEndReason) option
        Chain: CardId list
        AdditionalVisibility: AdditionalVisibility list
    }

    let create firstPlayer turnNumber phase zones lifePoints : BoardState =
        {
            PlayerTurn = firstPlayer
            TurnNumber = turnNumber
            Phase = phase
            Zones = zones
            LifePoints = lifePoints
            GameOver = None
            Chain = []
            AdditionalVisibility = []
        }

    let apply (state: BoardState) (events: Events) : BoardState =
        match events with
        | [] -> state
        | _ ->
            invalidOp
                "Board.apply is not implemented yet; non-empty event lists are unsupported in this step."