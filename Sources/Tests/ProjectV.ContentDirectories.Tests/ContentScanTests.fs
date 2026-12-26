module ProjectV.ContentDirectories.Tests.ContentScanTests

open System
open System.IO
open Xunit
open Swensen.Unquote
open ProjectV.ContentDirectories
open ProjectV.ContentDirectories.ContentModels
open ProjectV.ContentDirectories.Tests.Helpers


let private scanTimeout = TimeSpan.FromSeconds 10.0

let private findFilesAsync (tree: ContentTree) contentType =
    task {
        let! groups =
            (ContentFinder.FindContentForDirAsync tree.SelectedPath contentType).WaitAsync(scanTimeout)

        return groups.Values |> Seq.concat |> Seq.sort |> Seq.toList
    }

let private getPaths (tree: ContentTree) relativePaths =
    relativePaths |> List.map tree.GetPath |> List.sort

[<Fact>]
let ``A folder that links to itself returns its movie only once`` () =
    task {
        use tree = new ContentTree()
        tree.AddFile("Selected/A/extras/film.mkv")
        tree.AddFolderLink("Selected/A/extras/loop", "Selected/A/extras")

        let! actual = findFilesAsync tree ContentType.Movie

        let expected = getPaths tree [ "Selected/A/extras/film.mkv" ]
        test <@ actual = expected @>
    }

[<Fact>]
let ``Scan finds the files when two folders link to each other`` () =
    task {
        use tree = new ContentTree()
        tree.AddFile("Selected/A/film.mkv")
        tree.AddFolderLink("Selected/A/extras/forward", "External/Extras")
        tree.AddFolderLink("External/Extras/back", "Selected/A/extras")

        let! actual = findFilesAsync tree ContentType.Movie

        let expected = getPaths tree [ "Selected/A/film.mkv" ]
        test <@ actual = expected @>
    }

[<Fact>]
let ``Link back to the selected folder does not repeat files from the other folders`` () =
    task {
        use tree = new ContentTree()
        tree.AddFile("Selected/A/extras/first.mkv")
        tree.AddFile("Selected/B/second.mkv")
        tree.AddFolderLink("Selected/A/extras/back", "Selected")

        let! actual = findFilesAsync tree ContentType.Movie

        let expected = getPaths tree [ "Selected/A/extras/first.mkv"; "Selected/B/second.mkv" ]
        test <@ actual = expected @>
    }

[<Fact>]
let ``Linked folder outside of the selected folder keeps its files`` () =
    task {
        use tree = new ContentTree()
        tree.AddFile("External/Movies/Classics/film.mkv")
        tree.AddFolderLink("Selected/Linked", "External/Movies")
        tree.AddFolderLink("Selected/A/nested", "External/Movies")

        let! actual = findFilesAsync tree ContentType.Movie

        let expected =
            getPaths tree [
                "Selected/Linked/Classics/film.mkv"
                "Selected/A/nested/Classics/film.mkv"
            ]
        test <@ actual = expected @>
    }

[<Fact>]
let ``Links to a folder and to its child find the same movie only once`` () =
    task {
        use tree = new ContentTree()
        tree.AddFile("External/Movies/Classics/film.mkv")
        tree.AddFolderLink("Selected/A/all", "External/Movies")
        tree.AddFolderLink("Selected/A/classics", "External/Movies/Classics")

        let! actual = findFilesAsync tree ContentType.Movie

        let throughParent = tree.GetPath "Selected/A/all/Classics/film.mkv"
        let throughChild = tree.GetPath "Selected/A/classics/film.mkv"
        test <@ actual = [ throughParent ] || actual = [ throughChild ] @>
    }

[<Fact>]
let ``File that a link reaches again is found once at its real path`` () =
    task {
        use tree = new ContentTree()
        tree.AddFile("Selected/A/real/film.mkv")
        tree.AddFolderLink("Selected/A/alias", "Selected/A/real")

        let! actual = findFilesAsync tree ContentType.Movie

        let expected = getPaths tree [ "Selected/A/real/film.mkv" ]
        test <@ actual = expected @>
    }

[<Fact>]
let ``Unreadable folder does not hide the files of other folders`` () =
    task {
        use tree = new ContentTree()
        tree.AddFile("Selected/A/film.mkv")
        tree.AddFile("Selected/A/locked/private.mkv")
        tree.AddFile("Selected/A/open/clip.mkv")
        tree.AddFile("Selected/B/series.mkv")
        tree.DenyListing("Selected/A/locked")

        let! actual = findFilesAsync tree ContentType.Movie

        let expected =
            getPaths tree [
                "Selected/A/film.mkv"
                "Selected/A/open/clip.mkv"
                "Selected/B/series.mkv"
            ]
        test <@ actual = expected @>
    }

[<Fact>]
let ``File directly in the selected folder is found with the files of its subfolders`` () =
    task {
        use tree = new ContentTree()
        tree.AddFile("Selected/film.mkv")
        tree.AddFile("Selected/A/clip.mkv")
        tree.AddFile("Selected/A/B/series.mkv")

        let! actual = findFilesAsync tree ContentType.Movie

        let expected =
            getPaths tree [
                "Selected/film.mkv"
                "Selected/A/clip.mkv"
                "Selected/A/B/series.mkv"
            ]
        test <@ actual = expected @>
    }

[<Fact>]
let ``Page holds the files of the first extension before the files of the next one`` () =
    task {
        use tree = new ContentTree()
        tree.AddFile("Selected/A/a.mkv")
        tree.AddFile("Selected/A/b.mp4")
        tree.AddFile("Selected/A/sub/c.mkv")
        let paging = Some { Offset = 0; Count = 2 }

        let! groups =
            ContentFinder.FindContentForDirWithPagingAsync tree.SelectedPath ContentType.Movie paging

        let actual = groups.Values |> Seq.concat |> Seq.toList
        let expected = [ tree.GetPath "Selected/A/a.mkv"; tree.GetPath "Selected/A/sub/c.mkv" ]
        test <@ actual = expected @>
    }

[<Fact>]
let ``An offset page crosses the boundary between two extensions`` () =
    task {
        use tree = new ContentTree()
        tree.AddFile("Selected/A/a.mkv")
        tree.AddFile("Selected/A/b.mp4")
        tree.AddFile("Selected/A/sub/c.mkv")
        let paging = Some { Offset = 1; Count = 2 }

        let! groups =
            ContentFinder.FindContentForDirWithPagingAsync tree.SelectedPath ContentType.Movie paging

        let actual = groups.Values |> Seq.concat |> Seq.toList
        let expected = [ tree.GetPath "Selected/A/sub/c.mkv"; tree.GetPath "Selected/A/b.mp4" ]
        test <@ actual = expected @>
    }

[<Fact>]
let ``Letter case of an extension follows the rules of the file system`` () =
    task {
        use tree = new ContentTree()
        tree.AddFile("Selected/A/film.MKV")
        tree.AddFile("Selected/A/clip.mkv")
        let ignoresCase = File.Exists(tree.GetPath "Selected/A/film.mkv")

        let! actual = findFilesAsync tree ContentType.Movie

        let expected =
            getPaths tree [
                "Selected/A/clip.mkv"
                if ignoresCase then "Selected/A/film.MKV"
            ]
        test <@ actual = expected @>
    }

[<Fact>]
let ``Hidden folder keeps its files`` () =
    task {
        use tree = new ContentTree()
        tree.AddFile("Selected/A/.hidden/film.mkv")
        tree.HideFolder("Selected/A/.hidden")

        let! actual = findFilesAsync tree ContentType.Movie

        let expected = getPaths tree [ "Selected/A/.hidden/film.mkv" ]
        test <@ actual = expected @>
    }

[<Fact>]
let ``Links back to a selected folder alias and its child do not repeat movies`` () =
    task {
        use tree = new ContentTree()
        tree.AddFile("Selected/root.mkv")
        tree.AddFile("Selected/A/film.mkv")
        tree.AddFolderLink("Selected/A/loop", "Selected/A")
        tree.AddFolderLink("Selected/A/up", "Selected")
        tree.AddFolderLink("Alias", "Selected")

        let! groups =
            (ContentFinder.FindContentForDirAsync (tree.GetPath "Alias") ContentType.Movie).WaitAsync(scanTimeout)
        let actual = groups.Values |> Seq.concat |> Seq.sort |> Seq.toList
        let expected = getPaths tree [ "Alias/root.mkv"; "Alias/A/film.mkv" ]
        test <@ actual = expected @>
        test <@ groups.["Alias"] |> Seq.toList = [ tree.GetPath "Alias/root.mkv" ] @>
    }

[<Fact>]
let ``A link to a folder above the selected folder adds no movies`` () =
    task {
        use tree = new ContentTree()
        tree.AddFile("Selected/root.mkv")
        tree.AddFile("Selected/Sub/A/film.mkv")
        tree.AddFolderLink("Selected/Sub/A/up", "Selected")

        let! groups =
            (ContentFinder.FindContentForDirAsync (tree.GetPath "Selected/Sub/A") ContentType.Movie).WaitAsync(scanTimeout)
        let actual = groups.Values |> Seq.concat |> Seq.toList
        test <@ actual = [ tree.GetPath "Selected/Sub/A/film.mkv" ] @>
    }

[<Fact>]
let ``A readable selected folder does not need permission to list its parent`` () =
    task {
        use tree = new ContentTree()
        tree.AddFile("Selected/Movies/film.mkv")
        tree.DenyListing("Selected")

        let! groups =
            (ContentFinder.FindContentForDirAsync (tree.GetPath "Selected/Movies") ContentType.Movie).WaitAsync(scanTimeout)
        let actual = groups.Values |> Seq.concat |> Seq.toList
        test <@ actual = [ tree.GetPath "Selected/Movies/film.mkv" ] @>
    }
