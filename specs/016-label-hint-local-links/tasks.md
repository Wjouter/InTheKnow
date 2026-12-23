---

description: "Task list for 016 Label hint and local email links"
---

# Tasks: Label hint and local email links

**Input**: Design documents from `/specs/016-label-hint-local-links/`

**Prerequisites**: plan.md, spec.md, research.md (R1, R2), quickstart.md

**Tests**: included for US1 (SC-003). US2 is configuration and is walked by hand.

**Organization**: the stories do not depend on each other.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: can run in parallel (different files, no dependency on an unfinished task)
- Paths are from the repository root.

## Phase 1: User Story 1 - The hint names what an empty label gives (Priority: P1) 🎯 MVP

**Goal**: the hint shows the calendar's own name. **Independent Test**: quickstart.md, steps 1 and 2.

- [X] T001 [P] [US1] In `backend/InTheKnow.Tests/ChannelsTests.cs` and `backend/InTheKnow.Tests/NotificationApiTests.cs`, expect `defaultName` with and without a label, and see it fail
- [X] T002 [P] [US1] In `frontend/e2e/fixtures.ts`, give the calendar a label, and in `frontend/e2e/behaviour.spec.ts`, expect the calendar's own name in the hint, and see it fail
- [X] T003 [US1] Return `defaultName` in `backend/InTheKnow/Channels.cs` (research R1)
- [X] T004 [US1] Use it for the hint in `frontend/src/routes/calendars/[id]/notifications/+page.server.ts` and `+page.svelte`
- [X] T005 [P] [US1] Describe it in `specs/003-notification-channels/contracts/api.md`

## Phase 2: User Story 2 - Email links work in the local try-out (Priority: P2)

**Goal**: the links open their page. **Independent Test**: quickstart.md, steps 3 to 7.

- [X] T006 [US2] Publish the API's port and set `PublicBaseUrl` in `compose.yaml` (research R2)
- [X] T007 [US2] Correct the container section of `QUICKSTART.md` (FR-006)

## Phase 3: Polish

- [X] T008 Walk through quickstart.md with the containers
- [X] T009 Run every check, check that the branch merges with pull requests 39 and 40, and search the diff for real addresses and domains (constitution, principle II)

## Dependencies & Execution Order

T001 and T002 come before T003 and T004. Phase 2 can be done at any time. Phase 3 is last.

## Implementation Strategy

One pull request with a commit per story. Each can be reverted on its own.
