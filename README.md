# ProjectV

[![License](https://img.shields.io/hexpm/l/plug.svg)](https://github.com/Vasar007/ProjectV/blob/master/LICENSE)
[![Build](https://github.com/Vasar007/ProjectV/actions/workflows/build.yml/badge.svg)](https://github.com/Vasar007/ProjectV/actions/workflows/build.yml)
[![FOSSA Status](https://app.fossa.io/api/projects/git%2Bgithub.com%2FVasar007%2FProjectV.svg?type=shield)](https://app.fossa.io/projects/git%2Bgithub.com%2FVasar007%2FProjectV?ref=badge_shield)

[![GitHub wiki](https://img.shields.io/badge/Docs-GitHub%20wiki-brightgreen)](https://github.com/Vasar007/ProjectV/wiki)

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

Use the [test map][tests] to find the tests for each path and the gaps.

Open a [Build run][build] to see the coverage summary.
Download the `coverage-report` artifact and extract it.
Open `index.html` for line details.

The Linux job collects coverage from the Unit, Integration and Contract stages.
The Unit stage also runs C# tests without a category.
The F# tests run once in a separate Linux step.
The Windows job runs all tests that do not require Docker.
The report has no minimum coverage requirement.

See the [scenario tests](Docs/Testing/Scenarios/projectv-scenario-tests-overview.md)
to run the login, webhook and polling cases locally.

[build]: https://github.com/Vasar007/ProjectV/actions/workflows/build.yml
[tests]: Docs/Testing/Coverage/test-coverage.md

## Set up project guide

You can read full instruction in project [Wiki](https://github.com/Vasar007/ProjectV/wiki/Set-up-project).

## License information

This project is licensed under the terms of the [Apache License 2.0](LICENSE).

[![FOSSA Status](https://app.fossa.io/api/projects/git%2Bgithub.com%2FVasar007%2FProjectV.svg?type=large)](https://app.fossa.io/projects/git%2Bgithub.com%2FVasar007%2FProjectV?ref=badge_large)
