module ProjectV.ContentDirectories.Tests.ContentFinderTests

open System
open System.IO
open Xunit
open Swensen.Unquote
open ProjectV.ContentDirectories
open ProjectV.ContentDirectories.ContentModels


[<Fact>]
let ``Content directory path does not exist`` () =
    let contentType = ContentType.Movie

    raises<DirectoryNotFoundException>
        <@ ContentFinder.FindContentForDirAsync @"Z:\abc" contentType @>

[<Fact>]
let ``Content directory path contains invalid disk label`` () =
    let contentType = ContentType.Movie

    raises<IOException> <@ ContentFinder.FindContentForDirAsync @"ZaZ:\abc" contentType @>

[<Fact>]
let ``Content directory path contains invalid characters`` () =
    let contentType = ContentType.Movie

    raises<IOException> <@ ContentFinder.FindContentForDirAsync "a<b>c?" contentType @>

[<Fact>]
let ``Content directory path is too long and invalid`` () =
    let contentType = ContentType.Movie
    let path = String.replicate 10_000 "qwerty"

    raises<IOException> <@ ContentFinder.FindContentForDirAsync path contentType @>

[<Fact>]
let ``Content directory path is empty`` () =
    let contentType = ContentType.Movie

    raises<ArgumentException> <@ ContentFinder.FindContentForDirAsync String.Empty contentType @>

[<Fact>]
let ``Content type is out of range`` () =
    let (contentType: ContentType) = enum -1

    raises<ArgumentException> <@ ContentFinder.FindContentForDirAsync "." contentType @>

[<Fact>]
let ``Content directory path is null for "FindContentForDirAsync" call`` () =
    let contentType = ContentType.Movie

    raises<ArgumentNullException> <@ ContentFinder.FindContentForDirAsync null contentType @>

[<Fact>]
let ``Directory sequence is null for "FindContentForDirWithAsync" call`` () =
    let contentType = ContentType.Movie
    let f = fun (_: string) (_: ScannerArguments) -> Seq.empty<string>

    let seqGen = FileSeqGenerator.Sync(f)

    raises<ArgumentNullException>
        <@ ContentFinder.FindContentForDirWithAsync null seqGen contentType None @>

[<Fact>]
let ``Directory sequence is null for "FindContentAsync" call`` () =
    let contentType = ContentType.Movie
    let f = fun (_: string) (_: ScannerArguments) -> Seq.empty<string>

    let (args: ContentFinderArguments) = {
        DirectorySeq = null
        FileSeqGen = FileSeqGenerator.Sync(f)
        ContentType = contentType
        DirectoryExceptionHandler = None
        Paging = None
    }

    raises<ArgumentNullException> <@ ContentFinder.FindContentAsync args @>

[<Fact>]
let ``File in a drive root has the root as its group name`` () =
    task {
        let root = Path.GetPathRoot(AppContext.BaseDirectory)
        let rootFile = Path.Combine(root, "film.mkv")
        let folderFile = Path.Combine(root, "Movies", "clip.mkv")
        let files = Seq.ofList [ rootFile; folderFile ]

        let (args: ContentFinderArguments) = {
            DirectorySeq = Seq.singleton root
            FileSeqGen = FileSeqGenerator.Sync(fun _ _ -> files)
            ContentType = ContentType.Movie
            DirectoryExceptionHandler = None
            Paging = None
        }

        let! groups = ContentFinder.FindContentAsync args

        let actual = groups |> Seq.map (fun group -> (group.Key, List.ofSeq group.Value)) |> Seq.toList
        let expected = [ (root, [ rootFile ]); ("Movies", [ folderFile ]) ]
        test <@ actual = expected @>
    }
