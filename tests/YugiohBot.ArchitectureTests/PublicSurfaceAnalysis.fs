module YugiohBot.ArchitectureTestsPublicSurfaceAnalysis

open System
open System.IO
open System.Text.RegularExpressions

type DeclarationKind =
    | TypeDeclaration
    | ValueDeclaration
    | ModuleDeclaration

type PublicViolation =
    {
        Project: string
        File: string
        Line: int
        Kind: DeclarationKind
        Name: string
    }

type private FileScope =
    | PublicSurfaceFile
    | InternalModuleFile
    | NamespaceFile
    | PublicModuleFile

let private typeDeclarationPattern =
    Regex("""^\s*(?:[<>\[\]\(\),\s]|and\s+)*type\s+(?:(?:internal|private)\s+)?([\w']+)""", RegexOptions.Compiled)

let private valueDeclarationPattern =
    Regex("""^\s*(?:[<>\[\]\(\),\s]|and\s+)*let\s+(?:(?:inline|rec)\s+)*(?:(?:internal|private)\s+)?([\w']+)""", RegexOptions.Compiled)

let private moduleDeclarationPattern =
    Regex("""^\s*module\s+(?:(?:internal|private)\s+)?([\w'.]+)""", RegexOptions.Compiled)

let private explicitPublicModifierPattern =
    Regex("""^\s*(?:[<>\[\]\(\),\s]|and\s+|member\s+|static\s+|override\s+)*?(?:type|let|member|val)\s+public\b""", RegexOptions.Compiled)

let private isSignificantLine (line: string) =
    let trimmed = line.TrimStart()

    not (String.IsNullOrWhiteSpace trimmed)
    && not (trimmed.StartsWith("//", StringComparison.Ordinal))
    && not (trimmed.StartsWith("(*", StringComparison.Ordinal))

let private firstSignificantLine (lines: string[]) =
    lines
    |> Array.tryFindIndex isSignificantLine
    |> Option.map (fun index -> index, lines.[index].TrimStart())

let private classifyFileScope (fileName: string) (lines: string[]) =
    if fileName.EndsWith(".Public.fs", StringComparison.Ordinal) then
        PublicSurfaceFile
    else
        match firstSignificantLine lines with
        | None -> PublicModuleFile
        | Some(_, line) when line.StartsWith("module internal", StringComparison.Ordinal) -> InternalModuleFile
        | Some(_, line) when line.StartsWith("module private", StringComparison.Ordinal) -> InternalModuleFile
        | Some(_, line) when line.StartsWith("module", StringComparison.Ordinal) -> PublicModuleFile
        | Some(_, line) when line.StartsWith("namespace", StringComparison.Ordinal) -> NamespaceFile
        | _ -> PublicModuleFile

let private hasInternalOrPrivateModifier (line: string) =
    line.Contains(" internal ", StringComparison.Ordinal)
    || line.StartsWith("internal ", StringComparison.Ordinal)
    || line.Contains(" private ", StringComparison.Ordinal)
    || line.StartsWith("private ", StringComparison.Ordinal)

let private recordViolation project fileName line kind name violations =
    {
        Project = project
        File = fileName
        Line = line
        Kind = kind
        Name = name
    }
    :: violations

let private checkNamespaceLine project fileName lineNumber (line: string) violations =
    let violations =
        if explicitPublicModifierPattern.IsMatch line then
            recordViolation project fileName lineNumber ValueDeclaration "explicit public modifier" violations
        else
            violations

    let violations =
        match typeDeclarationPattern.Match line with
        | matchResult when matchResult.Success && not (hasInternalOrPrivateModifier line) ->
            recordViolation project fileName lineNumber TypeDeclaration matchResult.Groups.[1].Value violations
        | _ -> violations

    let violations =
        match valueDeclarationPattern.Match line with
        | matchResult when matchResult.Success && not (hasInternalOrPrivateModifier line) ->
            recordViolation project fileName lineNumber ValueDeclaration matchResult.Groups.[1].Value violations
        | _ -> violations

    match moduleDeclarationPattern.Match line with
    | matchResult when matchResult.Success && not (hasInternalOrPrivateModifier line) ->
        recordViolation project fileName lineNumber ModuleDeclaration matchResult.Groups.[1].Value violations
    | _ -> violations

let private checkPublicModuleLine project fileName lineNumber (line: string) violations =
    let violations =
        match typeDeclarationPattern.Match line with
        | matchResult when matchResult.Success ->
            recordViolation project fileName lineNumber TypeDeclaration matchResult.Groups.[1].Value violations
        | _ -> violations

    let violations =
        match valueDeclarationPattern.Match line with
        | matchResult when matchResult.Success ->
            recordViolation project fileName lineNumber ValueDeclaration matchResult.Groups.[1].Value violations
        | _ -> violations

    match moduleDeclarationPattern.Match line with
    | matchResult when matchResult.Success ->
        recordViolation project fileName lineNumber ModuleDeclaration matchResult.Groups.[1].Value violations
    | _ -> violations

let private checkInternalModuleLine project fileName lineNumber (line: string) violations =
    if explicitPublicModifierPattern.IsMatch line then
        recordViolation project fileName lineNumber ValueDeclaration "explicit public modifier" violations
    else
        violations

type private NestedScopeKind =
    | InternalNestedScope
    | PrivateNestedScope

type private ScopeStackEntry =
    {
        Kind: NestedScopeKind
        Indent: int
    }

let private lineIndent (line: string) =
    line.Length - line.TrimStart().Length

let private popScopesWhile (indent: int) (stack: ScopeStackEntry list) =
    let rec loop entries =
        match entries with
        | entry :: rest when indent <= entry.Indent -> loop rest
        | _ -> entries

    loop stack

let private pushNestedModuleScope (line: string) (indent: int) (stack: ScopeStackEntry list) =
    let trimmed = line.TrimStart()

    let kind =
        if trimmed.StartsWith("module private", StringComparison.Ordinal) then
            PrivateNestedScope
        else
            InternalNestedScope

    {
        Kind = kind
        Indent = indent
    }
    :: popScopesWhile indent stack

let private isNestedInternalOrPrivateModule (line: string) =
    let trimmed = line.TrimStart()

    trimmed.StartsWith("module internal", StringComparison.Ordinal)
    || trimmed.StartsWith("module private", StringComparison.Ordinal)

let private effectiveScope (fileScope: FileScope) (stack: ScopeStackEntry list) =
    match stack with
    | _ :: _ -> InternalModuleFile
    | [] -> fileScope

let private analyzeLines project fileName fileScope (lines: string[]) =
    lines
    |> Array.indexed
    |> Array.fold (fun (violations, scopeStack) (index, line) ->
        if not (isSignificantLine line) then
            violations, scopeStack
        else
            let lineNumber = index + 1
            let indent = lineIndent line

            let scopeStack =
                if isNestedInternalOrPrivateModule line then
                    pushNestedModuleScope line indent scopeStack
                else
                    scopeStack

            let scope = effectiveScope fileScope scopeStack

            let violations =
                match scope with
                | PublicSurfaceFile -> violations
                | NamespaceFile -> checkNamespaceLine project fileName lineNumber line violations
                | PublicModuleFile -> checkPublicModuleLine project fileName lineNumber line violations
                | InternalModuleFile -> checkInternalModuleLine project fileName lineNumber line violations

            violations, scopeStack) ([], [])
    |> fst

let findPublicViolationsInSource project fileName (source: string) =
    let lines = source.Split([| "\r\n"; "\n" |], StringSplitOptions.None)
    let scope = classifyFileScope fileName lines
    analyzeLines project fileName scope lines

let findPublicViolationsInFile (project: string) (filePath: string) =
    let fileName = Path.GetFileName filePath
    let source = File.ReadAllText filePath
    findPublicViolationsInSource project fileName source

let formatViolation (violation: PublicViolation) =
    sprintf
        "%s/%s:%d public %s '%s'"
        violation.Project
        violation.File
        violation.Line
        (match violation.Kind with
         | TypeDeclaration -> "type"
         | ValueDeclaration -> "value"
         | ModuleDeclaration -> "module")
        violation.Name
