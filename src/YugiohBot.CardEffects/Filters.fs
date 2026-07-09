namespace YugiohBot.CardEffects

open YugiohBot.Duel

module internal FiltersImpl =

    let hasType (monsterType: MonsterType) (fieldMonster: FieldMonster) =
        match fieldMonster.Card.info with
        | CardInfo.Monster (_, _, _, _, cardMonsterType, _) -> cardMonsterType = monsterType
        | _ -> false

    let hasAttribute (attribute: Attribute) (fieldMonster: FieldMonster) =
        match fieldMonster.Card.info with
        | CardInfo.Monster (_, _, _, _, _, cardAttribute) -> cardAttribute = attribute
        | _ -> false

    let anyOf (predicates: (FieldMonster -> bool) list) (fieldMonster: FieldMonster) =
        predicates |> List.exists (fun predicate -> predicate fieldMonster)

    let allOf (predicates: (FieldMonster -> bool) list) (fieldMonster: FieldMonster) =
        predicates |> List.forall (fun predicate -> predicate fieldMonster)

    let faceUp (fieldMonster: FieldMonster) =
        match fieldMonster.Position with
        | FaceUpAttack | FaceUpDefense -> true
        | FaceDownDefense -> false
