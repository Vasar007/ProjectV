# ProjectV

[![Latest release]][latest] [![Build on master]][ci] [![CodeQL on master]][scan]

Evaluate your things (movies, games, books e.t.c.) automatically based on popular databases with ratings.

## Usage examples

| Desktop app                                                                                      |
|--------------------------------------------------------------------------------------------------|
| ![Example of usage desktop app](Media/desktop_example.gif "Usage desktop app")                   |

| Telegram bot service                                                                             |
|--------------------------------------------------------------------------------------------------|
| ![Example of usage telegram bot service](Media/telegram_example.gif "Usage telegram bot service")|

| Console app                                                                                      |
|--------------------------------------------------------------------------------------------------|
| ![Example of usage console app](Media/console_example.gif "Usage console app")                   |

## Dependencies

Target .NET is 10.0 for all projects. Version of C# is 12.0, version of F# is 8.0.

You can install all dependencies using NuGet package manager.

## Test coverage

Use the [test map][tests] to find coverage by area and the main gaps.
The [scenario guide][scenarios] shows how to run authentication and
Telegram tests locally.

See [CI and releases](CONTRIBUTING.md#ci-scope) to find the coverage
report, diagnose a failed check or see what happens after a merge.

[latest release]: https://img.shields.io/github/v/release/Vasar007/ProjectV
[build on master]: https://github.com/Vasar007/ProjectV/actions/workflows/build.yml/badge.svg?branch=master
[codeql on master]: https://github.com/Vasar007/ProjectV/actions/workflows/codeql-analysis.yml/badge.svg?branch=master
[latest]: https://github.com/Vasar007/ProjectV/releases/latest
[ci]: https://github.com/Vasar007/ProjectV/actions/workflows/build.yml?query=branch%3Amaster
[scan]: https://github.com/Vasar007/ProjectV/actions/workflows/codeql-analysis.yml?query=branch%3Amaster
[scenarios]: Docs/Testing/Scenarios/projectv-scenario-tests-overview.md
[tests]: Docs/Testing/Coverage/test-coverage.md

## Set up project guide

[![GitHub wiki](https://img.shields.io/badge/wiki-guides-0969da)](https://github.com/Vasar007/ProjectV/wiki)

Follow the [setup instructions](https://github.com/Vasar007/ProjectV/wiki/Set-up-project).

### EF Core migrations (development)

Before running `dotnet ef migrations add` (or any other EF Core CLI command), set the
`DatabaseOptions__ConnectionString` environment variable to a valid Npgsql connection string:

```bash
export DatabaseOptions__ConnectionString="Host=localhost;Port=5432;Database=ProjectV;Username=postgres;Password=postgres"
```

The design-time factory (`ProjectVDbContextDesignTimeFactory`) throws `InvalidOperationException`
when this variable is unset — there is no hardcoded fallback.

## License information

[![Apache License 2.0][license-badge]][license] [![FOSSA Status][fossa]][report]

[license-badge]: https://img.shields.io/github/license/Vasar007/ProjectV
[license]: LICENSE
[fossa]: https://app.fossa.io/api/projects/git%2Bgithub.com%2FVasar007%2FProjectV.svg?type=shield
[report]: https://app.fossa.io/projects/git%2Bgithub.com%2FVasar007%2FProjectV?ref=badge_shield
