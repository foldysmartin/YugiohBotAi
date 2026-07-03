namespace YugiohBot.Console

open YugiohBot.Duel
open YugiohBot.GameLoop

[<NoEquality; NoComparison>]
type ConsoleIO =
    { ReadLine: unit -> string
      Write: string -> unit
      WriteLine: string -> unit }

module ConsolePlayer =

    let private applicableActions (state: GameState) : GameAction list =
        actions state
        |> List.filter (fun action ->
            match apply state action with
            | Ok _ -> true
            | Error _ -> false)

    let create (io: ConsoleIO) (humanPlayer: PlayerId) : Player =
        fun state ->
            io.WriteLine (Display.formatBoard humanPlayer state)
            let legal = applicableActions state

            let rec prompt () : GameAction =
                io.WriteLine ""
                io.WriteLine "Choose an action:"

                legal
                |> List.iteri (fun index action ->
                    let label = Display.formatAction humanPlayer state action
                    io.WriteLine $"[{index + 1}] {label}")

                io.WriteLine ""
                io.Write "Enter number: "
                let input = (io.ReadLine ()).Trim()

                match System.Int32.TryParse input with
                | true, choice when choice >= 1 && choice <= legal.Length ->
                    legal.[choice - 1]
                | _ ->
                    io.WriteLine $"Invalid choice \"{input}\". Enter a number from 1 to {legal.Length}."
                    prompt ()

            prompt ()
