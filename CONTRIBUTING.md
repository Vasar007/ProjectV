# Contributing to ProjectV

Thank you for your interest in contributing to ProjectV!

## Workflow

ProjectV follows a **GitHub-Milestone-driven** development process:

- **Phases and milestones:** Each development phase corresponds to one GitHub Milestone (e.g., `v0.9.8`). Milestones have no fixed deadlines — they ship when ready.
- **Task tracking:** Each task is one GitHub Issue linked to the active milestone. The implementing developer/agent posts notes on the Issue summarising decisions, nuances, and progress as work proceeds.
- **Pull requests:** Every PR must link at least one Issue using `closes #XXXX` (or `Part of #XXXX` for partial work) in the PR body. Opening a PR without a corresponding Issue is not allowed — create or find the Issue first.
- **Target branch:** From Phase 2 onward, all task work targets a long-lived feature branch per phase (see below). At phase end, a pull request merges the feature branch into `master`. Phase 1 used one PR per task directly to `master` — that exception is closed. A single PR that is not part of a phase (for example docs, a fix, or a dependency bump) targets `master` directly.
- **Branch naming (public contract — CI depends on these prefixes):** Use exactly these patterns:
  - `phase-NN/<short-name>` — for the work of a numbered phase (e.g., `phase-02/refactor-pipeline`). Short-lived per-task worktree branches extend this: `phase-NN/<short-name>/<task-short>`. Delete worktree branches after they merge back to the phase branch.
  - `feature/<short-name>` — for standalone feature work outside a numbered phase (e.g., `feature/admin-portal`, `feature/oauth-flow`).
  - `master` — the only long-lived non-feature branch.
  - Branches that do not match `phase-**` or `feature/**` (e.g., `wip/something`, `tmp/scratch`) will **not** trigger CI. That is intentional.
- **Note:** The `develop` branch was retired with Phase 1 (`v0.9.7`). `master` is the only long-lived branch on the remote.

## Branch Protection

The following rules are enforced on `master`:

- **No direct pushes.** All changes must arrive via a Pull Request.
- **Required status checks before merge:**
  - Build / ubuntu-latest (GitHub Actions `build.yml`)
  - Build / windows-latest (GitHub Actions `build.yml`)
  - CodeQL
- **Up-to-date requirement:** Branches must be up-to-date with `master` before merge (strict mode).
- **Linear history:** Squash merge or rebase merge only. Merge commits are not permitted.
- **Force-push blocked.**
- **Self-approval allowed:** As a solo maintainer, the author may merge their own PR after all required status checks pass. A required reviewer count is not enforced.

## CI Scope

CI runs automatically when the branch name matches the contract defined above:

| Event | Branches covered |
|-------|-----------------|
| `push` | `master`, `phase-**`, `feature/**` |
| `pull_request` (base branch) | `master`, `phase-**`, `feature/**` |
| CodeQL weekly cron | `master` (scheduled, Sundays 03:00 UTC) |

**Workflows triggered:**
- **`build.yml`** — Linux + Windows build matrix (restore, build, format check, tests).
- **`codeql-analysis.yml`** — C# static analysis on Windows (plus the cron schedule).

Branches that do not match the above patterns (e.g., `wip/something`, `tmp/scratch`) will **not** trigger CI. Name branches per the contract to get CI coverage.

## Build and Test Commands

All commands are run from the **repo root** (the directory containing this file):

```shell
# Restore NuGet packages
dotnet restore Sources/ProjectV.sln

# Build the cross-platform solution (Linux + Windows)
dotnet build Sources/ProjectV.sln --configuration Release --no-restore

# Restore and build the Windows-only solution (includes WPF DesktopApp; Windows only)
dotnet restore Sources/ProjectV.Desktop.sln
dotnet build Sources/ProjectV.Desktop.sln --configuration Release --no-restore

# Run all C# tests
dotnet test Sources/ProjectV.sln --configuration Release --no-build

# Run F# tests after the solution build (the solution test run does not find them)
dotnet test Sources/Tests/ProjectV.ContentDirectories.Tests/ProjectV.ContentDirectories.Tests.fsproj --configuration Release --no-build -p:Platform=x64

# Check code style (must produce no changes; mirrors the CI gate)
dotnet format Sources/ProjectV.sln --severity warn --verify-no-changes
```

Build and test through a solution. The project references use `$(SolutionDir)`, and only a solution build sets it.

**SDK requirement:** .NET 10 SDK is required locally. The WPF DesktopApp (`ProjectV.Desktop.sln`) requires Windows.

## Code Style

- **EditorConfig:** `.editorconfig` at `Sources/.editorconfig` is authoritative. Key rules: UTF-8 with BOM, 4-space indent, `System.*` usings first.
- **Namespaces:** The code uses block-scoped namespaces. No `.editorconfig` rule sets this, so follow the files around your change.
- **Warnings as errors:** `TreatWarningsAsErrors=true` is global. Do not suppress warnings to make a build pass — fix the root cause.
- **Central Package Management (CPM):** New NuGet packages add a `<PackageVersion>` entry in `Sources/Directory.Packages.props`. Individual `.csproj` files declare `<PackageReference Include="..." />` **without** a `Version` attribute.
- **Platforms:** `x64` only. Never add `AnyCPU` configurations.
- **Run `dotnet format`** before pushing to ensure the style gate passes in CI.

## Reporting Issues

Use the Issue templates in `.github/ISSUE_TEMPLATE/`:

- **Bug report** — for regressions and incorrect behaviour.
- **Feature request** — for new capabilities.

Link every Issue to the active GitHub Milestone before starting work.

## Workflow & Field Conventions

ProjectV uses a structured issue→branch→work→pr→review→merge workflow with GitHub field discipline for traceability.

### Standard workflow

1. **Issue first.** Every meaningful change starts as a GitHub Issue. Use the templates under `.github/ISSUE_TEMPLATE/`:
   - `bug_report.md` for defects.
   - `feature_request.md` for new functionality.
2. **Branch from `master` (phase start).** At the start of each phase, cut a long-lived feature branch: `git checkout -b phase-NN/<short-name>`. All task work for that phase commits to this branch.
3. **Work in commits.** Atomic commits per logical change. Conventional-commit prefixes preferred (`fix:`, `feat:`, `refactor:`, `chore:`, `docs:`, `ci:`, `test:`). Add the issue number to the subject where it helps, for example `fix: handle empty rating (#123)`.
4. **Open the PR (at phase end).** PR body must include `closes #<issue-number>` (or `refs #<n>` for related-but-not-closing). Fill in the `Testing` section of the PR template. Open the PR from the feature branch to `master`, for example with `gh pr create --base master`.
5. **Apply the field convention** (see below) on every PR and Issue.
6. **Review.** The reviewer on a feature-branch-to-master PR must be `Vasar007` — this is required (see field convention below). Task commits into the feature branch are not PRs, so no reviewer is needed there.
7. **Squash-merge.** Default: `gh pr merge <PR#> --squash --delete-branch=false` (preserves remote branches for post-mortem).

### GitHub field convention

Every Issue and PR **must** have the following fields set (mandatory, not recommended):

| Field | Purpose | Example |
|-------|---------|---------|
| **Assignee** | Owner of the work. | `Vasar007` (default and required). |
| **Labels** | Categorization. Every issue must have exactly one `type:` label, one or two `area:` labels, and exactly one `priority:` label. The `priority:` label is one of `priority: Blocker`, `priority: Critical`, `priority: High`, `priority: Medium` or `priority: Low`. A `status:` label is optional. A closed issue that was done must have `status: Resolved`. | `type: Code Maintenance` + `area: Dependencies` + `area: Tests` + `priority: Medium`. |
| **Milestone** | Release scope. Use the next open milestone (e.g., `v0.9.8`) for in-flight work; closed milestones for already-released work (assigned via API where `gh` CLI refuses closed milestones). | `v0.9.8`. |
| **Project** | Long-running project board for cross-milestone tracking. | `ProjectV v1.0.0` (number 2). |
| **Reviewers** | Required on every feature-branch-to-master PR (the PR at phase end). | `Vasar007`. Not needed for task commits into the feature branch (those are not PRs). |
| **Development** | GitHub auto-links via `closes #<n>` / `fixes #<n>` keywords in PR body. No manual action needed when keywords are used correctly. | Implicit via `closes #330` in PR body. |
| **Relationships (optional)** | Use parent/sub-issue links when an issue is decomposed into multiple sub-issues. | Sub-issue under a phase tracking issue. |

`gh` commands to apply the convention:

```shell
# PR
gh pr edit <PR#> \
  --add-assignee Vasar007 \
  --milestone <vX.Y.Z> \
  --add-label "type: Code Maintenance" \
  --add-label "area: <area>" \
  --add-reviewer Vasar007
gh project item-add 2 --owner Vasar007 --url <pr-url>

# Issue
gh issue edit <#> \
  --add-assignee Vasar007 \
  --milestone <vX.Y.Z> \
  --add-label "type: <type>" \
  --add-label "area: <area>" \
  --add-label "priority: <priority>"
gh project item-add 2 --owner Vasar007 --url <issue-url>
```

For closed milestones, `gh` CLI refuses — fall back to direct API:

```shell
gh api -X PATCH repos/Vasar007/ProjectV/issues/<#> -F milestone=<numeric-milestone-id>
```

### Long-lived feature branch per phase (default from Phase 2 onward)

Starting with Phase 2, one long-lived feature branch per phase is the **default model**. One PR per task directly to `master` is reserved for exceptional cases explicitly approved by the repository owner (Phase 1 used that exception because .NET 10 SDK availability was uncertain and each upgrade needed independent validation before continuing — that risk is now resolved).

**Mechanics:**

1. At phase start, branch from `master`: `git checkout -b phase-NN/<short-name>`.
2. All task work commits to that branch. A task can be one commit or several; the person or the agent who does the task decides.
3. If a task needs an isolated worktree (e.g., a sweeping rename), the worktree branch is created from the **phase feature branch**, not from `master`. After the commits of the task land back on the phase branch (merge or rebase), the worktree branch is deleted; the phase branch continues.
4. When all tasks of the phase are done and the builds are green, open the PR from the feature branch to `master`. The PR, field convention, review, and squash-merge steps of the standard workflow above apply to this PR. The repository owner reviews the full cumulative diff, and then squash-merges the PR or requests changes.
5. Do **not** open per-task PRs into `master` mid-phase. Do **not** squash-merge per-task worktree branches into `master` before the phase is complete.
6. Review bypass (`gh pr merge --admin`) is **off by default**. Use only for genuine pre-existing CI hiccups that the repository owner has explicitly acknowledged.

### Issue Comment Lifecycle

Every Issue created for a phase task gets three categories of comments. This mirrors the two-comment protocol in `dev-essentials:feature-pipeline` (Task Comment #1 + Task Comment #2) and adds a closing summary, so that the issue tracker stands on its own as a record.

1. **Initial plan comment** — posted _when work begins on the issue_ (immediately before the work on the code starts). Contents: one-line restatement of the objective, 2–4 bullets on the planned approach, key constraints/risks, PR or branch name where the work will land, "implementation starts now", footer `(comment posted by Claude Code at <UTC timestamp>)`.

2. **Follow-up comment(s)** — posted _only when the plan changes mid-execution_ (scope expansion, new sub-tasks discovered, blocker, approach pivot). Contents: what changed, why, new approach, updated PR/branch info, footer.

3. **Closing summary** — posted _when the issue closes_ (whether by `closes #N` PR keyword or `gh issue close`). Contents: what was actually done (1–3 sentences), PR number(s) + merge SHA(s), any deferred work, footer `(closing summary by Claude Code at <UTC timestamp>)` or `(retroactive summary ...)` for backfills.

Post via `gh issue comment <n> --repo Vasar007/ProjectV --body-file <path>` (use `--body-file` for multi-line markdown bodies — they don't survive shell-quoting reliably).
