module YugiohBot.Tests.Property.PlayerPairInvariants

open global.FsCheck
open global.FsCheck.Xunit
open YugiohBot.Board

/// PlayerPair is the total two-player value used by board state: both entries always exist, so
/// callers never have to deal with a missing player.
[<Property(MaxTest = 200)>]
let ``get returns the value for each player`` (left: int) (right: int) =
    let pair = { Player1 = left; Player2 = right }

    PlayerPair.get Player1 pair = left
    && PlayerPair.get Player2 pair = right

[<Property(MaxTest = 100)>]
let ``map applies the same function to both sides`` (left: int) (right: int) (offset: int) =
    let pair = { Player1 = left; Player2 = right }

    PlayerPair.map (fun value -> value + offset) pair =
        { Player1 = left + offset; Player2 = right + offset }

[<Property(MaxTest = 100)>]
let ``mapByPlayer receives the player that owns each side`` (left: int) (right: int) =
    let pair = { Player1 = left; Player2 = right }

    let labelled =
        PlayerPair.mapByPlayer (fun player value -> player, value) pair

    labelled = { Player1 = (Player1, left); Player2 = (Player2, right) }

[<Property(MaxTest = 100)>]
let ``toList lists player 1 then player 2`` (left: int) (right: int) =
    let pair = { Player1 = left; Player2 = right }

    PlayerPair.toList pair = [ Player1, left; Player2, right ]

[<Property(MaxTest = 100)>]
let ``updating one side leaves the other unchanged`` (left: int) (right: int) (replacement: int) =
    let pair = { Player1 = left; Player2 = right }
    let updated = { pair with Player2 = replacement }

    PlayerPair.get Player1 updated = left
    && PlayerPair.get Player2 updated = replacement

[<Property(MaxTest = 100)>]
let ``board zones stay total for both players`` (leftZones: int) (rightZones: int) =
    let zones: PlayerPair<int> = { Player1 = leftZones; Player2 = rightZones }

    PlayerPair.toList zones |> List.length = 2
    && PlayerPair.get Player1 zones = leftZones
    && PlayerPair.get Player2 zones = rightZones
