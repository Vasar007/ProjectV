# ProjectV test coverage

Use this map to find the tests for a behavior. For exact inputs and
expected results, open the linked tests.

[Domain](#domain) · [Application](#application) ·
[Infrastructure](#infrastructure) · [Run the tests](#run-the-tests)

## Domain

| Area                | What the tests cover                            |
| ------------------- | ----------------------------------------------- |
| [Ratings]           | Provider scores, normalization and rating rules |
| [Models] and [JSON] | Identifiers, equality and JSON serialization    |
| [Media directories] | Folder scans, page boundaries and invalid paths |

The F# tests cover files in the selected folder and its subfolders.
They also check link cycles and pages that span two file extensions.
They do not cover [activity policies].

## Application

| Area                   | What the tests cover                              |
| ---------------------- | ------------------------------------------------- |
| [Shell] and [builders] | Shell setup and configuration validation          |
| [Shell jobs]           | Save results, rejected saves and crawler failures |
| [Jobs]                 | Scheduling inputs and validation                  |
| [Input]                | Reading titles and choosing sources               |
| [Search]               | Sending queries and reporting provider failures   |
| [Pipeline]             | Job completion with and without output actions    |
| [Output]               | Grouping, sorting and saving results              |

The [shell jobs] use `Shell.Run` with one crawler and in-memory output.
The tests compare the movie and score at the destination with the expected
values. An accepted save returns `Ok`. A rejected save returns
`OutputUnsaved`. If the crawler fails or cancels the search, the shell
returns `Error` without saving.

The [pipeline] tests cover jobs with no search results and jobs without
output actions. In the latter case the caller can still read both
ratings after the job finishes.

## Infrastructure

| Area                       | What the tests cover                          |
| -------------------------- | --------------------------------------------- |
| [Service clients]          | Login and retries after temporary failures    |
| [Database]                 | Storage and lookup of jobs, users and tokens  |
| [TMDb], [OMDb] and [Steam] | Provider requests and response handling       |
| [Web scenarios]            | Access, job requests and Telegram updates      |
| [Logging]                  | Log setup and overlapping stack traces        |

The database integration tests use PostgreSQL in Docker. They do not
apply migrations. The provider tests use [local responses], so they
cannot detect changes to a live service.

## Run the tests

Use the [build and test commands] for a full run or a run without Docker.
The [coverage report] shows C# coverage without a minimum threshold.
See the [build workflow] for test selection and the [collector] for
coverage exclusions.

[Ratings]: ../../../Sources/Tests/ProjectV.Appraisers.Tests
[Models]: ../../../Sources/Tests/ProjectV.Models.Tests
[JSON]: ../../../Sources/Tests/ProjectV.Common.Tests/ModelSerializationTests.cs
[Media directories]: ../../../Sources/Tests/ProjectV.ContentDirectories.Tests
[activity policies]: ../../../Sources/Libraries/ProjectV.Activities/PolicyModels.fs
[Shell]: ../../../Sources/Tests/ProjectV.Core.Tests/ShellTests.cs
[Shell jobs]: ../../../Sources/Tests/ProjectV.Core.Tests/Scenarios/ShellRunTests.cs
[builders]: ../../../Sources/Tests/ProjectV.Core.Tests/ShellBuilders
[Jobs]: ../../../Sources/Tests/ProjectV.Executors.Tests
[Input]: ../../../Sources/Tests/ProjectV.InputProcessing.Tests
[Search]: ../../../Sources/Tests/ProjectV.Crawlers.Tests
[Pipeline]: ../../../Sources/Tests/ProjectV.DataPipeline.Tests
[Output]: ../../../Sources/Tests/ProjectV.OutputProcessing.Tests
[Service clients]: ../../../Sources/Tests/ProjectV.Core.Tests/Net
[Database]: ../../../Sources/Tests/ProjectV.DataAccessLayer.Tests
[TMDb]: ../../../Sources/Tests/ProjectV.TmdbService.Tests
[OMDb]: ../../../Sources/Tests/ProjectV.OmdbService.Tests
[Steam]: ../../../Sources/Tests/ProjectV.SteamService.Tests
[local responses]: ../../../Sources/Tests/Fixtures
[Web scenarios]: ../Scenarios/projectv-scenario-tests-overview.md
[Logging]: ../../../Sources/Tests/ProjectV.Core.Tests/Logging
[build and test commands]: ../../../CONTRIBUTING.md#build-and-test-commands
[coverage report]: ../../../README.md#test-coverage
[build workflow]: ../../../.github/workflows/build.yml
[collector]: ../../../Sources/Tests/coverlet.runsettings
