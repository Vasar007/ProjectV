# ProjectV test coverage

Choose a path to open its tests. Each row describes a result that the
tests require. Each section also identifies gaps in coverage.

[Domain](#domain) · [Application](#application) ·
[Infrastructure](#infrastructure) · [Build and report](#build-and-report)

## Domain

### Ratings and models

These unit tests separate the provider formulas from the common score.
For example, the Steam test expects a price change from 19.00 to 14.25
to produce a score of -4.75. The normalized scores include popularity
for TMDb, Metascore for OMDb and the final price for Steam.

| Unit tests           | Expected result                                     |
| -------------------- | --------------------------------------------------- |
| [Appraiser]          | Each score stays with its item across calls.        |
| [BasicAppraisal]     | The score equals the original vote average.         |
| [Normalization]      | A constant field contributes zero to the sum.       |
| [Provider scores]    | TMDb uses popularity. OMDb uses the vote average.   |
| [AppraisersManager]  | Each flow keeps its own set of registrations.       |
| [BasicInfo equality] | Close vote averages match the same dictionary key.  |
| [JSON]               | Movie and game records retain their `Kind` in JSON. |
| [Identifiers]        | Invalid text gives no ID through `TryParse`.        |
| [TMDb errors]        | The exception keeps its message and cause.          |

[UserId] and [JobId] share the identifier tests. Both reject an empty
GUID. Parsing a valid ID preserves its value.

### F# content and policies

[ContentFinder] rejects invalid paths, null directory sequences and
an unknown content type. These tests do not scan a valid media directory.
The suite has no tests for the ID and name guards in [PolicyModels].

## Application

### Shell and clients

| Unit tests         | Expected result                                    |
| ------------------ | -------------------------------------------------- |
| [Shell]            | Disposal releases the registered crawler.          |
| [XML builder]      | A reset discards each manager from the last build. |
| [Builder director] | The active builder runs each step in order.        |
| [SimpleExecutor]   | The constructor keeps the job ID, count and delay. |
| [Login client]     | Login reads both tokens or returns the 401 error.  |
| [HTTP retries]     | Retries stop on success or at the retry limit.     |

`ShellBuilderDirector` calls the builder that the caller supplies.
`ShellBuilderFromXDocument` reads the configuration from XML.
The tests cover the [executor] schedule.
They do not run jobs or exercise the error paths in [Shell.Run].

### Data flow

| Integration tests  | Expected result                                       |
| ------------------ | ----------------------------------------------------- |
| [CSV input]        | The reader keeps quoted commas and filters by status. |
| [InputManager]     | The flow skips an input after removal.                |
| [CrawlersManager]  | Each crawler gets the query and the output flag once. |
| [DataflowPipeline] | `Execute` waits for delivery to both destinations.    |
| [OutputManager]    | Each group lists the highest score first.             |

The input test requires the three-character title `Her` in the output.
[InputTransmitter] removes repeated titles within each source before
the titles reach `InputtersFlow`.
This test cannot show that the flow completes after it rejects a title.
[Issue 344] describes that risk.

The pipeline uses real dataflow blocks and a local search function.
A search with no matches must finish without a rating.
The output tests also require every destination to accept the batch.
The crawler tests inspect the causes of an `AggregateException`.
If the search fails before it returns a stream, the flow reports the
original exception. If reading the first result fails, the flow preserves
that exception as the cause of a `TaskFaultedException`.

## Infrastructure

### Application logging

The [shared test setup] gives ordinary tests an empty logging configuration.
The [NLog integration test] loads `NLog.config` from the build output
in a separate logger factory. The rule must send Debug messages to the
file target and exclude Trace messages.
The test renders two lines as one in memory. It does not write to the
application log or test concurrent file access.

### Database

[Context tests] cover EF Core tracking of users and tokens as separate
records. [Record tests] reject blank user fields and a missing owner ID.
These unit tests run without PostgreSQL.

The [fixture] starts PostgreSQL via Testcontainers in Docker.
EF Core creates the schema with `EnsureCreatedAsync`.
The suite does not apply migrations.
The user tests require a match across upper and lower case.

| Integration tests | Expected result                                        |
| ----------------- | ------------------------------------------------------ |
| [Schema]          | The `tokens.user_name` column stores a UUID.           |
| [Jobs]            | An update changes only the selected job.               |
| [Users]           | Name lookup treats `%` and `_` as literal characters.  |
| [Refresh tokens]  | A lookup by owner preserves the token hash and expiry. |

### Provider contracts

[WireMock.Net][server] serves local [JSON samples][fixtures].
Each test requires one matching request with HTTP 200.
An unmatched request cannot pass as a missing movie or game.
The TMDb tests also cover image hosts and sizes.

| Contract tests | Expected result                                         |
| -------------- | ------------------------------------------------------- |
| [TMDb]         | Search returns the requested page or an empty page.     |
| [OMDb]         | The client reads vote counts with a comma separator.    |
| [Steam]        | App IDs match names. Game details include the discount. |

### Web services

| Integration tests   | Expected result                                        |
| ------------------- | ------------------------------------------------------ |
| [Requests]          | Anonymous GET and POST requests return 401.            |
| [Sign-up]           | If sign-up is off, the response is 422 with `S02`.     |
| [Login]             | A host with a different signing key rejects the token. |
| [Update controller] | A text update forwards the chat ID and text once.      |
| [Webhook]           | The bot greets the same chat once for `/start`.        |
| [Polling]           | Each chat can cancel only its own pending request.     |

The [test host] runs the web endpoints in memory. A registered user
can log in and access the requests endpoint with the issued token.
A wrong password must yield no tokens. The polling tests use a local
Telegram substitute and require shutdown to cancel the next poll.
The suite does not exercise token renewal or submit a job through
[ProcessingController].
See the [scenario guide] for request examples and commands to run
the controller tests and scenarios separately.

## Build and report

The [Build workflow] runs the C# stages on Linux in this order.

1. Unit includes tests without a category. It excludes Integration and
   Contract.
2. Integration includes tests with `Category=Integration` unless they
   also have `Category=Contract`.
3. Contract includes every test with `Category=Contract`.

Linux runs F# separately. Windows runs the solution with
`RequiresDocker!=true`. This includes the web tests and excludes
the PostgreSQL cases. See the [local commands] for both modes.

The [coverage report] combines results from the Linux C# stages.
Open `index.html` in the extracted `coverage-report` artifact for line details.
The [collector] excludes test assemblies, the desktop app, migrations
and designer files. A failed stage can leave gaps in the report.
No minimum percentage applies.

[Appraiser]: ../../../Sources/Tests/ProjectV.Appraisers.Tests/AppraiserTests.cs
[AppraisersManager]: ../../../Sources/Tests/ProjectV.Appraisers.Tests/AppraisersManagerTests.cs
[BasicAppraisal]: ../../../Sources/Tests/ProjectV.Appraisers.Tests/BasicAppraisalTests.cs
[BasicInfo equality]: ../../../Sources/Tests/ProjectV.Models.Tests/Data/BasicInfoEqualityTests.cs
[Build workflow]: ../../../.github/workflows/build.yml
[Builder director]: ../../../Sources/Tests/ProjectV.Core.Tests/ShellBuilders/ShellBuilderDirectorTests.cs
[collector]: ../../../Sources/Tests/coverlet.runsettings
[ContentFinder]: ../../../Sources/Tests/ProjectV.ContentDirectories.Tests/ContentFinderTests.fs
[Context tests]: ../../../Sources/Tests/ProjectV.DataAccessLayer.Tests/ProjectVDbContextTests.cs
[coverage report]: ../../../README.md#test-coverage
[CrawlersManager]: ../../../Sources/Tests/ProjectV.Crawlers.Tests/CrawlersManagerTests.cs
[CSV input]: ../../../Sources/Tests/ProjectV.InputProcessing.Tests/CsvFileReaderTests.cs
[DataflowPipeline]: ../../../Sources/Tests/ProjectV.DataPipeline.Tests/DataflowPipelineTests.cs
[executor]: ../../../Sources/Libraries/ProjectV.Executors/SimpleExecutor.cs
[fixture]: ../../../Sources/Tests/ProjectV.DataAccessLayer.Tests/Integration/Infrastructure/PostgresFixture.cs
[fixtures]: ../../../Sources/Tests/Fixtures
[HTTP retries]: ../../../Sources/Tests/ProjectV.Core.Tests/Net/HttpClientPollyPolicyTests.cs
[Identifiers]: ../../../Sources/Tests/ProjectV.Models.Tests/ValueObjects/GuidIdTests.cs
[InputManager]: ../../../Sources/Tests/ProjectV.InputProcessing.Tests/InputManagerTests.cs
[InputTransmitter]: ../../../Sources/Libraries/ProjectV.InputProcessing/WebService/InputTransmitter.cs
[Issue 344]: https://github.com/Vasar007/ProjectV/issues/344
[JobId]: ../../../Sources/Tests/ProjectV.Models.Tests/ValueObjects/JobIdTests.cs
[Jobs]: ../../../Sources/Tests/ProjectV.DataAccessLayer.Tests/Integration/Jobs/DatabaseJobInfoServiceTests.cs
[JSON]: ../../../Sources/Tests/ProjectV.Common.Tests/ModelSerializationTests.cs
[local commands]: ../../../AGENTS.md#build--test
[Login]: ../../../Sources/Tests/ProjectV.CommunicationWebService.Tests/Scenarios/Authentication/JwtAuthenticationTests.cs
[Login client]: ../../../Sources/Tests/ProjectV.Core.Tests/Net/CommunicationServiceClientTests.cs
[NLog integration test]: ../../../Sources/Tests/ProjectV.Core.Tests/Logging/NLogConfigurationTests.cs
[Normalization]: ../../../Sources/Tests/ProjectV.Appraisers.Tests/BasicAppraisalNormalizedTests.cs
[OMDb]: ../../../Sources/Tests/ProjectV.OmdbService.Tests/OmdbContractTests.cs
[OutputManager]: ../../../Sources/Tests/ProjectV.OutputProcessing.Tests/OutputManagerTests.cs
[PolicyModels]: ../../../Sources/Libraries/ProjectV.Activities/PolicyModels.fs
[Polling]: ../../../Sources/Tests/ProjectV.TelegramBotWebService.Tests/Scenarios/TelegramPollingTests.cs
[ProcessingController]: ../../../Sources/WebServices/ProjectV.ProcessingWebService/v1/Controllers/ProcessingController.cs
[Provider scores]: ../../../Sources/Tests/ProjectV.Appraisers.Tests/ProviderAppraisalTests.cs
[Record tests]: ../../../Sources/Tests/ProjectV.DataAccessLayer.Tests/UserRecordTests.cs
[Refresh tokens]: ../../../Sources/Tests/ProjectV.DataAccessLayer.Tests/Integration/Tokens/DatabaseRefreshTokenInfoServiceTests.cs
[Requests]: ../../../Sources/Tests/ProjectV.CommunicationWebService.Tests/Controllers/RequestsControllerTests.cs
[scenario guide]: ../Scenarios/projectv-scenario-tests-overview.md
[Schema]: ../../../Sources/Tests/ProjectV.DataAccessLayer.Tests/Integration/Schema/PostgresSchemaTests.cs
[server]: ../../../Sources/Tests/Fixtures/ContractServer.cs
[shared test setup]: ../../../Sources/Tests/Shared/TestLogging.cs
[Shell]: ../../../Sources/Tests/ProjectV.Core.Tests/ShellTests.cs
[Shell.Run]: ../../../Sources/Libraries/ProjectV.Core/Shell.cs
[Sign-up]: ../../../Sources/Tests/ProjectV.CommunicationWebService.Tests/Controllers/UsersControllerTests.cs
[SimpleExecutor]: ../../../Sources/Tests/ProjectV.Executors.Tests/SimpleExecutorTests.cs
[Steam]: ../../../Sources/Tests/ProjectV.SteamService.Tests/SteamContractTests.cs
[test host]: ../../../Sources/Tests/Shared/Web/WebApplicationTestBase.cs
[TMDb]: ../../../Sources/Tests/ProjectV.TmdbService.Tests/TmdbContractTests.cs
[TMDb errors]: ../../../Sources/Tests/ProjectV.Models.Tests/Exceptions/CannotGetTmdbConfigExceptionTests.cs
[Update controller]: ../../../Sources/Tests/ProjectV.TelegramBotWebService.Tests/Controllers/UpdateControllerTests.cs
[UserId]: ../../../Sources/Tests/ProjectV.Models.Tests/ValueObjects/UserIdTests.cs
[Users]: ../../../Sources/Tests/ProjectV.DataAccessLayer.Tests/Integration/Users/DatabaseUserInfoServiceTests.cs
[Webhook]: ../../../Sources/Tests/ProjectV.TelegramBotWebService.Tests/Scenarios/Webhook/TelegramWebhookTests.cs
[XML builder]: ../../../Sources/Tests/ProjectV.Core.Tests/ShellBuilders/ShellBuilderFromXDocumentTests.cs
