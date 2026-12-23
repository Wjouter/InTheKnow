# Implementation Plan: .NET 11 backend upgrade

**Branch**: `claude/project-thread-n41k1z` | **Date**: 2026-12-23 | **Spec**: [spec.md](./spec.md)

## Summary

Move the backend, its tests, image and CI to .NET 11 and every direct package to its newest stable release
([research R1](./research.md)). The trial needed no change to the code. What is left is one test for the accepted
difference in event texts (R3), the processor requirement in DEPLOY.md, and the version in the documents.

## Technical Context

**Language/Version**: C# on .NET 11 (SDK 11.0.101, runtime 11.0.1). The web interface is not touched.

**Primary Dependencies**: ASP.NET Core 11, Npgsql 11, Ical.Net 5.2.4, Otp.NET 1.4.1. No new package.

**Storage**: PostgreSQL 18, unchanged. No migration and no data change, so there is no data-model.md.

**Testing**: xunit.v3 with `dotnet test`, also on the system of the image. By hand: the real images on one database and the
walk of [quickstart.md](./quickstart.md).

**Target Platform**: the Docker image `aspnet:11.0` (Ubuntu 26.04) on Linux, amd64 with x86-64-v2 or arm64.

**Project Type**: web application. This feature is in `backend/`, the CI workflow and the documents.

**Performance Goals**: not slower. Measured as equal (R5).

**Constraints**: the same API, settings, emails and log rules. None of these changes, so there is no contracts folder.

**Scale/Scope**: about 12 files, of which 2 are generated lockfiles.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Check | Result |
|---|---|---|
| I. Simplicity First | Only versions change. No new language features, settings or layers. | PASS |
| I. New dependency | None. | PASS |
| II. Minimal data | Nothing new is stored. | PASS |
| II. Secrets and deployment details | Documents use placeholders. | PASS |
| II. Input at the trust boundary | Link parsing gets stricter; the address check, limits and trusted proxies keep their tests (R2). | PASS |
| II. Established libraries for authentication | Unchanged. Passwords stored by one version work on the other. | PASS |
| Technology constraints | Still .NET and PostgreSQL. Licenses unchanged, lockfiles updated, images on a major tag. | PASS |
| Workflow: automated check for non-trivial logic | The one difference gets a test (R3). | PASS |

**Re-check after Phase 1**: still PASS.

## Project Structure

### Documentation (this feature)

```text
specs/014-dotnet-11-upgrade/
├── spec.md
├── plan.md              # This file
├── research.md          # Decisions R1 to R6
├── quickstart.md        # How to check the result
├── checklists/
│   └── requirements.md
└── tasks.md             # Made by /speckit-tasks, not here
```

### Source Code (repository root)

```text
Directory.Build.props                   # net11.0
.github/workflows/ci.yml                # SDK of the backend job
.specify/memory/constitution.md         # the version in one example
README.md, QUICKSTART.md                # SDK version
DEPLOY.md                               # processor requirement
backend/
├── Dockerfile                          # sdk:11.0 and aspnet:11.0
├── InTheKnow/
│   ├── InTheKnow.csproj                # Npgsql, Ical.Net
│   └── packages.lock.json              # generated
└── InTheKnow.Tests/
    ├── InTheKnow.Tests.csproj          # test packages
    ├── packages.lock.json              # generated
    └── FeedParserTests.cs              # + the backslash
```

**Structure Decision**: the existing layout stays. `backend/Dockerfile` keeps its name, because the `app` profile of 013
builds from it.

## Risks

| Risk | What limits it |
|---|---|
| Real calendars differ from the examples | The wrong reading only concerns a backslash before an n. The maintainer watches the first check after the release |
| A stored link no longer parses, which would stop the app at startup | Links are stored normalised; 20 kinds were tried (R2) |
| 013 is merged first and also changed QUICKSTART.md | Different lines; the app profile is tried after the merge |

## Complexity Tracking

No violations.
