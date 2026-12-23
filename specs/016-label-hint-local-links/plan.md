# Implementation Plan: Label hint and local email links

**Branch**: `claude/project-thread-ssv6j0` | **Date**: 2026-12-23 | **Spec**: [spec.md](./spec.md)

## Summary

Two independent fixes. The notifications endpoint of a calendar also returns the name without the label, and the hint
uses it (research R1). The local container setup publishes the API on localhost and points the links of the public
pages there (research R2).

## Technical Context

**Language/Version**: C# on .NET 10, TypeScript 6 and Svelte 5, Docker Compose. Nothing depends on the versions, so the
upgrades of 014 and 015 do not matter.

**Primary Dependencies**: unchanged.

**Storage**: PostgreSQL, read only. No stored data changes, so there is no data-model.md.

**Testing**: xUnit for the endpoint, Playwright for the hint, and a manual walk of the container setup
([quickstart.md](./quickstart.md)).

**Target Platform**: unchanged.

**Project Type**: web application.

**Constraints**: `name` keeps its meaning in the API, and `deploy/` does not change (FR-002, FR-005).

**Scale/Scope**: one query, one line in a page, and three lines in `compose.yaml`.

**Contract**: the endpoint is described in
[003 contracts/api.md](../003-notification-channels/contracts/api.md), which is updated in place.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Check | Result |
|---|---|---|
| I. Simplicity First | One extra field and one published port. No proxy, service or dependency. | PASS |
| II. Minimal data | Nothing new is stored. The user already sees the calendar's own name when there is no label. | PASS |
| II. Secrets and deployment details | None. | PASS |
| II. Trust boundary | The API port is bound to 127.0.0.1, in the local setup only (FR-004). | PASS |
| II. HTTPS outside local development | Plain HTTP on localhost only. | PASS |
| Workflow: automated check | The endpoint and the hint get tests that fail without the fix. | PASS |

**Re-check after Phase 1**: still PASS.

## Project Structure

### Documentation (this feature)

```text
specs/016-label-hint-local-links/
├── spec.md
├── plan.md              # This file
├── research.md          # Decisions R1 and R2
├── quickstart.md        # How to check the result
├── checklists/
│   └── requirements.md
└── tasks.md
```

### Source Code (repository root)

```text
backend/InTheKnow/Channels.cs                                   # defaultName
backend/InTheKnow.Tests/ChannelsTests.cs, NotificationApiTests.cs
frontend/src/routes/calendars/[id]/notifications/               # the hint
frontend/e2e/fixtures.ts, behaviour.spec.ts
compose.yaml                                                    # port and PublicBaseUrl
QUICKSTART.md
specs/003-notification-channels/contracts/api.md
```

**Structure Decision**: the existing layout stays.

## Complexity Tracking

No violations.
