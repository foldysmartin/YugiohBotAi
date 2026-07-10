module YugiohBot.ArchitectureTests

open System
open System.IO
open Xunit

open YugiohBot.ArchitectureTestsPublicSurfaceAnalysis

let private solutionRoot =
    Path.GetFullPath(Path.Combine(__SOURCE_DIRECTORY__, "..", ".."))

let private srcRoot = Path.Combine(solutionRoot, "src")

let private libraryProjects =
    [|
        "YugiohBot.Shuffle"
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

let private isPublicSurfaceFile (fileName: string) =
    fileName.EndsWith(".Public.fs", StringComparison.Ordinal)

let private isExemptFromInternalRequirement (fileName: string) =
    fileName.Equals("Program.fs", StringComparison.Ordinal)

[<Fact>]
let ``PublicSurfaceFilesExist for every library project`` () =
    for projectName in libraryProjects do
        let publicFiles =
            listFsFiles projectName
            |> List.filter isPublicSurfaceFile

        let message =
            sprintf
                "%s must contain at least one *.Public.fs file, but found none in %s."
                projectName
                (projectSourceDirectory projectName)

        Assert.NotEmpty(publicFiles)
        Assert.True(not publicFiles.IsEmpty, message)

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
            if not (isPublicSurfaceFile fileName) && not (isExemptFromInternalRequirement fileName) then
                let path = Path.Combine(projectSourceDirectory projectName, fileName)
                let content = File.ReadAllText(path)

                let message =
                    sprintf
                        "%s/%s must declare an internal module or internal type, but no 'module internal' or 'type internal' declaration was found."
                        projectName
                        fileName

                Assert.True(isInternalImplementationFile content, message)

let private publicSurfaceExemptFiles =
    Set [ "Program.fs" ]

let private isExemptFromPublicSurfaceCheck (fileName: string) =
    publicSurfaceExemptFiles.Contains fileName

[<Fact>]
let ``NoPublicTypesOrMethods outside PublicSurfaceFiles for every library project`` () =
    let violations =
        [
            for projectName in libraryProjects do
                for fileName in listFsFiles projectName do
                    if not (isPublicSurfaceFile fileName) && not (isExemptFromPublicSurfaceCheck fileName) then
                        let path = Path.Combine(projectSourceDirectory projectName, fileName)

                        for violation in findPublicViolationsInFile projectName path do
                            violation
        ]

    let message =
        if violations.IsEmpty then
            "All non-public-surface files are internal-only."
        else
            "Public types or methods found outside *.Public.fs files:\n"
            + (violations |> List.sortBy (fun violation -> violation.Project, violation.File, violation.Line) |> List.map formatViolation |> String.concat "\n")

    Assert.True(violations.IsEmpty, message)
