module internal ProjectV.ContentDirectories.DirectoryTree

open System
open System.Collections.Generic
open System.IO


let private ignoreCase =
    OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()

let private pathComparer =
    if ignoreCase then StringComparer.OrdinalIgnoreCase else StringComparer.Ordinal

let private getParents (path: string) =
    Path.GetDirectoryName path
    |> Seq.unfold (fun (parent: string) ->
        if isNull parent then None else Some (parent, Path.GetDirectoryName parent))

// A cloud placeholder is also a reparse point, but it has no link target.
let private findLinkTarget (directory: DirectoryInfo) (realPath: string) =
    if directory.Attributes.HasFlag(FileAttributes.ReparsePoint) then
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
            findLinkTarget directory directory.FullName
            |> Option.filter (fun target -> target.Exists)
        with
            | :? IOException
            | :? UnauthorizedAccessException -> None

let readOrSkip exceptionHandler (directoryName: string) (read: string -> seq<'Entry>) =
    try
        read directoryName |> Seq.toList
    with
        | :? IOException
        | :? UnauthorizedAccessException as ex ->
            exceptionHandler ex directoryName
            []

/// <summary>
/// Finds the folder and all its subfolders, level by level. Linked folders follow the real ones.
/// Each real folder occurs once, and a link to a parent folder adds nothing. So a link cycle ends.
/// </summary>
let getDirectories exceptionHandler (selectedTarget: FileSystemInfo option) (directoryName: string) =
    // Compare children by their target paths, but return the paths under the selected folder.
    let fullPath =
        match selectedTarget with
        | Some target -> Path.Join(target.FullName, Path.GetFileName directoryName)
        | None -> Path.GetFullPath directoryName
    let visited = HashSet<string>(getParents fullPath, pathComparer)
    let folders = Queue<string * string>()
    let links = Queue<string * string>()
    let directories = ResizeArray<string>()

    let enqueue path realPath directory =
        try
            match findLinkTarget directory realPath with
                | Some target -> links.Enqueue((path, target.FullName))
                | None        -> folders.Enqueue((path, realPath))
        with
            | :? IOException
            | :? UnauthorizedAccessException as ex ->
                exceptionHandler ex path

    enqueue directoryName fullPath (DirectoryInfo(directoryName))

    while folders.Count + links.Count > 0 do
        let (path, realPath) =
            if folders.Count > 0 then folders.Dequeue() else links.Dequeue()

        if visited.Add(realPath) then
            directories.Add(path)

            let children =
                readOrSkip exceptionHandler path (fun name ->
                    DirectoryInfo(name).EnumerateDirectories())

            for child in children do
                enqueue (Path.Join(path, child.Name)) (Path.Join(realPath, child.Name)) child

    List.ofSeq directories
