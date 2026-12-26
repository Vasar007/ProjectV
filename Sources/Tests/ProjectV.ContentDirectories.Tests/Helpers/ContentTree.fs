namespace ProjectV.ContentDirectories.Tests.Helpers

open System
open System.Diagnostics
open System.IO
open System.Security.AccessControl
open System.Security.Principal


/// <summary>
/// Owns a folder tree on the disk. A scan starts at the folder "Selected".
/// </summary>
type ContentTree() =
    // The temporary folder of Windows can have a short name. Link targets always have the long one.
    let root = Path.Combine(AppContext.BaseDirectory, "content-tree-" + Guid.NewGuid().ToString("N"))
    let links = ResizeArray<string>()
    let deniedFolders = ResizeArray<string>()

    let getPath (relativePath: string) =
        Path.GetFullPath(Path.Combine(root, relativePath))

    let createFolder (relativePath: string) =
        Directory.CreateDirectory(getPath relativePath).FullName

    // A junction needs no administrator rights on Windows. A symbolic link does.
    let createJunction (link: string) (target: string) =
        let startInfo =
            ProcessStartInfo("cmd.exe", "/d /c mklink /J \"" + link + "\" \"" + target + "\"")
        startInfo.CreateNoWindow <- true
        startInfo.UseShellExecute <- false
        startInfo.RedirectStandardOutput <- true

        use mklink = Process.Start(startInfo)
        let output = mklink.StandardOutput.ReadToEnd()
        mklink.WaitForExit()
        if mklink.ExitCode <> 0 then
            invalidOp ("Could not create the junction " + link + ". " + output)

    let setListing isAllowed (path: string) =
        if OperatingSystem.IsWindows() then
            use user = WindowsIdentity.GetCurrent()
            let rule =
                FileSystemAccessRule(user.User, FileSystemRights.ListDirectory, AccessControlType.Deny)
            let directory = DirectoryInfo(path)
            let security = directory.GetAccessControl()
            if isAllowed then
                security.RemoveAccessRuleSpecific(rule)
            else
                security.AddAccessRule(rule)
            directory.SetAccessControl(security)
        elif isAllowed then
            File.SetUnixFileMode(
                path, UnixFileMode.UserRead ||| UnixFileMode.UserWrite ||| UnixFileMode.UserExecute)
        else
            // Deny listing but allow access to a known child, as on Windows.
            File.SetUnixFileMode(path, UnixFileMode.UserExecute)

    let canList (path: string) =
        try
            Directory.GetFileSystemEntries(path) |> ignore
            true
        with :? UnauthorizedAccessException ->
            false

    do createFolder "Selected" |> ignore

    member _.SelectedPath = getPath "Selected"

    member _.GetPath(relativePath: string) = getPath relativePath

    member _.AddFile(relativePath: string) =
        let path = getPath relativePath
        Directory.CreateDirectory(Path.GetDirectoryName(path)) |> ignore
        File.WriteAllText(path, String.Empty)

    member _.HideFolder(relativePath: string) =
        if OperatingSystem.IsWindows() then
            File.SetAttributes(getPath relativePath, FileAttributes.Directory ||| FileAttributes.Hidden)

    member _.AddFolderLink(relativePath: string, relativeTarget: string) =
        let link = getPath relativePath
        let target = createFolder relativeTarget
        Directory.CreateDirectory(Path.GetDirectoryName(link)) |> ignore

        if OperatingSystem.IsWindows() then
            createJunction link target
        else
            Directory.CreateSymbolicLink(link, target) |> ignore

        links.Add(link)

    member _.DenyListing(relativePath: string) =
        let path = getPath relativePath
        setListing false path
        deniedFolders.Add(path)

        if canList path then
            invalidOp "This user ignores folder permissions, so the test cannot prove anything. Use a normal user."

    interface IDisposable with
        member _.Dispose() =
            for path in deniedFolders do
                setListing true path

            // A scan that still runs ends when its links are gone.
            for link in links do
                Directory.Delete(link)

            Directory.Delete(root, true)
