module internal ProjectV.ContentDirectories.DirectoryTree

open System
open System.Collections.Generic
open System.IO
open System.IO.Enumeration
open ProjectV.ContentDirectories


let private ignoreCase =
    OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()

let private pathComparer =
    if ignoreCase then StringComparer.OrdinalIgnoreCase else StringComparer.Ordinal

let private getParents (path: string) =
    Path.GetDirectoryName path
    |> Seq.unfold (fun (parent: string) ->
        if isNull parent then None else Some (parent, Path.GetDirectoryName parent))

// A cloud placeholder is also a reparse point, but it has no link target.
let private findLinkTarget (attributes: FileAttributes) (realPath: string) =
    if attributes.HasFlag(FileAttributes.ReparsePoint) then
        DirectoryInfo(realPath).ResolveLinkTarget(true) |> Option.ofObj
    else
        None

// Resolving an alias is optional. A readable folder can have a parent that denies listing.
let tryGetSelectedTarget (directoryName: string) =
    let directory = DirectoryInfo(directoryName)
    if isNull directory.Parent then
        None
    else
        try
            findLinkTarget directory.Attributes directory.FullName
            |> Option.filter (fun target -> target.Exists)
        with
            | :? IOException
            | :? UnauthorizedAccessException -> None

[<Struct>]
type private Entry =
    | Folder of name: string * attributes: FileAttributes
    | Match of index: int * filePath: string
    | Skip

let private classify (patterns: string array) (entry: byref<FileSystemEntry>) =
    if entry.IsDirectory then Folder (entry.FileName.ToString(), entry.Attributes)
    else
        let mutable i = 0
        while i < patterns.Length &&
              not (FileSystemName.MatchesSimpleExpression(patterns[i].AsSpan(), entry.FileName, ignoreCase)) do
            i <- i + 1
        if i = patterns.Length then Skip else Match (i, entry.ToSpecifiedFullPath())

/// <summary>
/// Finds the files that match the patterns. All files of the first pattern come first.
/// For each pattern, the folders come level by level, and linked folders follow the real ones.
/// Each real folder is read once, and a link to a parent folder adds nothing. So a link cycle ends.
/// </summary>
let findFiles (args: ContentModels.ScannerArguments) (selectedTarget: FileSystemInfo option)
              includeSubfolders (directoryName: string) =
    let exceptionHandler = args.DirectoryExceptionHandler
    let fullPath =
        match selectedTarget with
        | Some target when includeSubfolders -> Path.Join(target.FullName, Path.GetFileName directoryName)
        | Some target -> target.FullName
        | None -> Path.GetFullPath directoryName
    let visited = HashSet<string>(getParents fullPath, pathComparer)
    let folders = Queue<string * string>()
    let links = Queue<string * string>()
    let patterns = List.toArray args.FileNamePatterns
    let files = Array.init patterns.Length (fun _ -> ResizeArray<string>())
    let options = EnumerationOptions(AttributesToSkip = enum 0, IgnoreInaccessible = false)
    let transform = FileSystemEnumerable<Entry>.FindTransform(fun entry -> classify patterns &entry)

    let enqueue path realPath attributes =
        try
            // Only the starting folder comes without an entry from the directory enumeration.
            let flags =
                match attributes with
                    | ValueSome value -> value
                    | ValueNone -> DirectoryInfo(path).Attributes
            match findLinkTarget flags realPath with
                | Some target -> links.Enqueue((path, target.FullName))
                | None        -> folders.Enqueue((path, realPath))
        with
            | :? IOException
            | :? UnauthorizedAccessException as ex ->
                exceptionHandler ex path

    if includeSubfolders then
        enqueue directoryName fullPath ValueNone
    else
        folders.Enqueue((directoryName, fullPath))

    while folders.Count + links.Count > 0 do
        let (path, realPath) =
            if folders.Count > 0 then folders.Dequeue() else links.Dequeue()

        if visited.Add(realPath) then
            try
                for entry in FileSystemEnumerable<Entry>(path, transform, options) do
                    match entry with
                        | Folder (name, attributes) when includeSubfolders ->
                            let child = Path.Join(path, name)
                            let realChild = if path = realPath then child else Path.Join(realPath, name)
                            enqueue child realChild (ValueSome attributes)
                        | Match (index, file) -> files[index].Add(file)
                        | _ -> ()
            with
                | :? IOException
                | :? UnauthorizedAccessException as ex ->
                    exceptionHandler ex path

    files |> Seq.concat
