# AGENTS.md

This file provides guidance to coding agents when working with code in this repository.

## Project Overview

**ProjectV** — auto-evaluates "things" (movies, games, books) by aggregating ratings from popular databases (OMDb, TMDb, Steam). Surfaces include a WPF desktop app, console app, ASP.NET Core web services, and a Telegram bot.

The code is in `Sources/`. Run each command below from the repo root.

## Build & Test

```shell
dotnet restore Sources/ProjectV.sln
dotnet build   Sources/ProjectV.sln --configuration Release --no-restore
# The PostgreSQL integration tests use Testcontainers. Start Docker with Linux containers for the full run.
dotnet test    Sources/ProjectV.sln --configuration Release --no-build
# Without Docker, run the other tests.
dotnet test    Sources/ProjectV.sln --configuration Release --no-build --filter "RequiresDocker!=true"
dotnet test    Sources/ProjectV.sln --configuration Release --no-build --filter "FullyQualifiedName~MyTestMethod"
# To run just the F# tests after the solution build:
dotnet test    Sources/Tests/ProjectV.ContentDirectories.Tests/ProjectV.ContentDirectories.Tests.fsproj --configuration Release --no-build -p:Platform=x64
dotnet format  Sources/ProjectV.sln --severity warn --verify-no-changes   # style gate of CI
# Windows only, with the WPF DesktopApp:
dotnet restore Sources/ProjectV.Desktop.sln
dotnet build   Sources/ProjectV.Desktop.sln --configuration Release --no-restore
```

- Build and test through a solution. The project references use `$(SolutionDir)`, and only a solution build sets it.
- `Sources/ProjectV.sln` holds every project except `ProjectV.DesktopApp`. The desktop app targets `net10.0-windows` and uses WPF, so it is only in `Sources/ProjectV.Desktop.sln`.
- Both solutions have only the `x64` platform (`Debug|x64` and `Release|x64`).
- CI: `.github/workflows/build.yml` and `.github/workflows/codeql-analysis.yml`.

## Stack & Versions

- **TFMs**: `net10.0` (libs/web/tests/console), `net10.0-windows` (desktop only). Defined in `Sources/Directory.Build.props`.
- **Languages**: C# `12.0`, F# `8.0`.
- Warnings are errors. Do **not** suppress a warning to make a build pass. Fix the root cause.
- Package versions: `Sources/Directory.Packages.props`. Code style: `Sources/.editorconfig`.

## Branch & PR Model

- `master` — the only permanent branch. Each phase also has a long-lived `phase-NN/<short-name>` branch until it merges.
- Phase work (Phase 2 onward) goes into its phase branch. At phase end, the phase branch reaches `master` through a normal pull request. Single PRs outside a phase (docs, fixes, dependency bumps) target `master`. See `CONTRIBUTING.md`.
- `develop` was retired with Phase 1 (`v0.9.7`).
- For a single PR, branch from `master`. Every PR follows the PR template at `.github/pull_request_template.md` — it requires linking an issue and a `Testing` section.

## Skills That Apply Here

This is a C# repo, so the personal-marketplace `dotnet-backend-dev` skills apply (XML docs, conventions hub, exception/wrapper/config/test creation). The repo does **not** use NSwag, EF Core migrations to Cosmos DB, Mapperly, or Clean-Architecture-with-DDD layering — apply only the skills that match what you actually see in the code, and don't force foreign patterns (e.g. don't introduce CQRS or domain aggregates where none exist).

## Things Not To Do

- Don't add `AnyCPU` to project/solution configurations.
- Do not add `ProjectV.DesktopApp` to `Sources/ProjectV.sln`. The Linux build then fails, because the SDK imports each project of the solution, and the Linux SDK has no WPF targets.
