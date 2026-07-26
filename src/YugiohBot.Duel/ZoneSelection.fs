namespace YugiohBot.Duel

open YugiohBot.Board

/// <summary>
/// Shared 0 / 1 / many empty-zone selection used by spell/trap placement and summon pipelines.
/// </summary>
module internal ZoneSelection =

    let private continueWithZones
        (zoneIndices: int list)
        (makeTarget: int -> Target)
        (eventsForZone: int -> Events)
        : GameAction -> Result<ActionResolution, GameError> =
        fun action ->
            match action with
            | SelectTarget target ->
                match zoneIndices |> List.tryFind (fun i -> makeTarget i = target) with
                | Some zoneIndex ->
                    Ok (ActionResolution.Resolvable (fun _ -> eventsForZone zoneIndex))
                | None -> Error (InvalidSelectTarget target)
            | other -> Error (ActionNotAvailable other)

    /// <summary>
    /// Always open zone selection when at least one empty zone exists (including a single zone).
    /// </summary>
    let awaitEmptyZones
        (emptyZoneIndices: int list)
        (noEmptyError: GameError)
        (makeTarget: int -> Target)
        (eventsForZone: int -> Events)
        : Result<ActionResolution, GameError> =
        match emptyZoneIndices with
        | [] -> Error noEmptyError
        | zoneIndices ->
            let choices = zoneIndices |> List.map (fun i -> SelectTarget (makeTarget i))

            Ok (
                ActionResolution.AwaitingInput (
                    choices,
                    continueWithZones zoneIndices makeTarget eventsForZone
                )
            )

    /// <summary>
    /// Auto-resolve a single empty zone; pause for choice when multiple; error when none.
    /// </summary>
    let resolveEmptyZones
        (emptyZoneIndices: int list)
        (noEmptyError: GameError)
        (makeTarget: int -> Target)
        (eventsForZone: int -> Events)
        : Result<ActionResolution, GameError> =
        match emptyZoneIndices with
        | [] -> Error noEmptyError
        | [ zoneIndex ] -> Ok (ActionResolution.Resolvable (fun _ -> eventsForZone zoneIndex))
        | zoneIndices -> awaitEmptyZones zoneIndices noEmptyError makeTarget eventsForZone
