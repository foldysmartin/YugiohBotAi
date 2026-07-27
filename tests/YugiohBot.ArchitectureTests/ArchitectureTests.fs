module YugiohBot.ArchitectureTests

open System
open System.IO
open System.Xml.Linq
open Xunit

let private solutionRoot =
    Path.GetFullPath(Path.Combine(__SOURCE_DIRECTORY__, "..", ".."))

let private srcRoot = Path.Combine(solutionRoot, "src")

let private libraryProjects =
    [|
        "YugiohBot.Shuffle"
        "YugiohBot.Board"
        "YugiohBot.Duel"
        "YugiohBot.CardEffects"
        "YugiohBot.Cards"
        "YugiohBot.GameLoop"
        "YugiohBot.RandomPlayer"
    |]

let private projectSourceDirectory (projectName: string) =
    Path.Combine(srcRoot, projectName)

let private listFsFiles (projectName: string) =
    let directory = projectSourceDirectory projectName
    Directory.EnumerateFiles(directory, "*.fs", SearchOption.TopDirectoryOnly)
    |> Seq.map Path.GetFileName
    |> Seq.sort
    |> Seq.toList

let private listFsiFiles (projectName: string) =
    let directory = projectSourceDirectory projectName
    Directory.EnumerateFiles(directory, "*.fsi", SearchOption.TopDirectoryOnly)
    |> Seq.map Path.GetFileName
    |> Seq.sort
    |> Seq.toList

let private readCompiledSourceFiles (projectName: string) =
    let fsprojPath = Path.Combine(projectSourceDirectory projectName, projectName + ".fsproj")
    let doc = XDocument.Load fsprojPath

    doc.Descendants(XName.Get "Compile")
    |> Seq.choose (fun element ->
        element.Attribute(XName.Get "Include")
        |> Option.ofObj
        |> Option.map (fun attribute -> attribute.Value))
    |> Seq.filter (fun fileName -> fileName.EndsWith(".fs") || fileName.EndsWith(".fsi"))
    |> Seq.toList

let private hasFsiPair (projectName: string) (fileName: string) =
    let stem = Path.GetFileNameWithoutExtension fileName
    let fsiFileName = stem + ".fsi"
    listFsiFiles projectName |> List.contains fsiFileName

let private isExemptFromInternalRequirement (projectName: string) (fileName: string) =
    fileName.Equals("Program.fs", StringComparison.Ordinal)
    || hasFsiPair projectName fileName

[<Fact>]
let ``SignatureFilesExist for every library project`` () =
    for projectName in libraryProjects do
        let fsiFiles =
            Directory.EnumerateFiles(projectSourceDirectory projectName, "*.fsi")
            |> Seq.toList

        let message =
            sprintf
                "%s must contain at least one *.fsi file in %s."
                projectName
                (projectSourceDirectory projectName)

        Assert.NotEmpty(fsiFiles)
        Assert.True(not fsiFiles.IsEmpty, message)

[<Fact>]
let ``FsiImplementationPairs for every library project`` () =
    for projectName in libraryProjects do
        let directory = projectSourceDirectory projectName
        let compiled = readCompiledSourceFiles projectName

        for fsiFile in listFsiFiles projectName do
            let stem = Path.GetFileNameWithoutExtension fsiFile
            let fsFile = stem + ".fs"
            let fsPath = Path.Combine(directory, fsFile)

            let diskMessage =
                sprintf
                    "%s: %s must have a paired %s on disk."
                    projectName
                    fsiFile
                    fsFile

            Assert.True(File.Exists fsPath, diskMessage)

            match List.tryFindIndex ((=) fsiFile) compiled with
            | None ->
                Assert.Fail(
                    sprintf
                        "%s: %s must be listed in %s.fsproj."
                        projectName
                        fsiFile
                        projectName
                )
            | Some fsiIndex ->
                let orderMessage =
                    sprintf
                        "%s: %s must appear immediately before %s in %s.fsproj."
                        projectName
                        fsiFile
                        fsFile
                        projectName

                Assert.True(fsiIndex + 1 < compiled.Length, orderMessage)
                Assert.Equal(fsFile, compiled.[fsiIndex + 1])

[<Fact>]
let ``NoLegacyPublicApiFiles exist under src`` () =
    let legacyFiles =
        Directory.EnumerateFiles(srcRoot, "PublicApi.fs", SearchOption.AllDirectories)
        |> Seq.toList

    let message =
        sprintf
            "Legacy PublicApi.fs files are forbidden. Found: %s."
            (legacyFiles |> String.concat ", ")

    Assert.Empty(legacyFiles)
    Assert.True(legacyFiles.IsEmpty, message)

let private isInternalImplementationFile (content: string) =
    content.Contains("module internal", StringComparison.Ordinal)
    || content.Contains("type internal", StringComparison.Ordinal)

[<Fact>]
let ``NonPublicFilesAreInternal for every library project`` () =
    for projectName in libraryProjects do
        for fileName in listFsFiles projectName do
            if not (isExemptFromInternalRequirement projectName fileName) then
                let path = Path.Combine(projectSourceDirectory projectName, fileName)
                let content = File.ReadAllText(path)

                let message =
                    sprintf
                        "%s/%s must declare an internal module or internal type, but no 'module internal' or 'type internal' declaration was found."
                        projectName
                        fileName

                Assert.True(isInternalImplementationFile content, message)

let private isCommentOrBlankLine (line: string) =
    let trimmed = line.TrimStart()
    trimmed.Length = 0
    || trimmed.StartsWith("//", StringComparison.Ordinal)
    || trimmed.StartsWith("(*", StringComparison.Ordinal)

[<Fact>]
let ``NoModuleLevelMutable under src libraries`` () =
    let violations =
        [
            for projectName in libraryProjects do
                let directory = projectSourceDirectory projectName

                for path in Directory.EnumerateFiles(directory, "*.fs", SearchOption.TopDirectoryOnly) do
                    let lines = File.ReadAllLines path

                    for lineNumber = 1 to lines.Length do
                        let line = lines.[lineNumber - 1]

                        if
                            not (isCommentOrBlankLine line)
                            && line.Contains("let mutable", StringComparison.Ordinal)
                        then
                            yield sprintf "%s:%d" path lineNumber
        ]

    let message =
        sprintf
            "Module-level 'let mutable' is forbidden under src/. Found: %s"
            (violations |> String.concat "; ")

    Assert.True(List.isEmpty violations, message)

let private testsRoot = Path.Combine(solutionRoot, "tests")

let private behaviouralTestRoots =
    [|
        Path.Combine(testsRoot, "YugiohBot.Tests")
    |]

let private isBoardApplyCall (line: string) =
    let trimmed = line.TrimStart()

    not (isCommentOrBlankLine line)
    && (trimmed.Contains("Board.apply ", StringComparison.Ordinal)
        || trimmed.Contains("Board.apply(", StringComparison.Ordinal)
        || trimmed.Contains("Board.apply<", StringComparison.Ordinal)
        || trimmed.Contains("YugiohBot.Board.Board.apply ", StringComparison.Ordinal)
        || trimmed.Contains("YugiohBot.Board.Board.apply(", StringComparison.Ordinal))

[<Fact>]
let ``NoBoardApplyCalls under tests`` () =
    let violations =
        [
            for root in behaviouralTestRoots do
                if Directory.Exists root then
                    for path in Directory.EnumerateFiles(root, "*.fs", SearchOption.AllDirectories) do
                        let lines = File.ReadAllLines path

                        for lineNumber = 1 to lines.Length do
                            let line = lines.[lineNumber - 1]

                            if isBoardApplyCall line then
                                yield sprintf "%s:%d" path lineNumber
        ]

    let message =
        sprintf
            "tests/ must not call Board.apply; mutate boards via Duel.createGame / createOnGoingGame / Duel.apply. Found: %s"
            (violations |> String.concat "; ")

    Assert.True(List.isEmpty violations, message)
