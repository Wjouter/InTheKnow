---

description: "Task list for 015 Svelte upgrade"
---

# Tasks: Svelte upgrade

**Input**: Design documents from `/specs/015-svelte-upgrade/`

**Prerequisites**: plan.md, spec.md, research.md (R1 to R4), quickstart.md

**Tests**: included. FR-003 and FR-009 ask for them.

**Organization**: US1 and US2 are one change: the upgrade. The tests that protect US1 come first, on the current version.
US3 is separate.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: can run in parallel (different files, no dependency on an unfinished task)
- Paths are from the repository root.

## Phase 1: Foundational (behaviour tests on the current version)

- [X] T001 In `frontend/e2e/fixtures.ts` and `frontend/e2e/api-stub.ts`, add a personal preset that calendars follow, and a `badrule-` token for which saving a filter is refused with the number of the rule
- [X] T002 In `frontend/e2e/behaviour.spec.ts`, test a form without a dialog: one request, no page load, the button disabled meanwhile, focus back on it (US1-1)
- [X] T003 In `frontend/e2e/behaviour.spec.ts`, test the preset confirmation with the button and with Enter, cancelled and confirmed (US1-3), and a confirmation dialog, cancelled and confirmed (US1-2)
- [X] T004 In `frontend/e2e/behaviour.spec.ts`, test the rule editor: move, add, remove, the saved rules, and the error mark on the refused rule (US1-5)
- [X] T005 Run every check in `frontend/` on the current version and commit (FR-003)

**Checkpoint**: everything after this is judged by these tests.

## Phase 2: User Story 1 and 2 - Same app, newest Svelte (Priority: P1) 🎯 MVP

**Goal**: Svelte 5.63 without deprecated syntax. **Independent Test**: the unchanged tests of Phase 1 pass.

- [X] T006 [US2] Set `svelte` to `^5.63.0` in `frontend/package.json` and update `frontend/package-lock.json`, without updating anything else (research R1)
- [X] T007 [US2] Replace `use:enhance` in `frontend/src/lib/components/` and `frontend/src/routes/`, and correct the comment in `frontend/src/lib/enhance.svelte.ts` (research R2)
- [X] T008 [US2] Replace `class:` and `{@const}` in `frontend/src/lib/components/`, `frontend/src/routes/+layout.svelte` and `frontend/src/routes/calendars/[id]/filter/+page.svelte` (research R2)
- [X] T009 [US2] Run every check from a clean installation: 0 warnings, 0 conflicts, 0 vulnerabilities, and the first search of quickstart.md finds nothing (FR-006 to FR-008)
- [X] T010 [US1] Compare screenshots of every page in both versions (quickstart.md, step 1)

## Phase 3: User Story 3 - No blocked fonts (Priority: P3)

**Goal**: 0 blocked resources. **Independent Test**: the check of T011.

- [X] T011 [US3] In `frontend/e2e/contrast.spec.ts`, expect no message about the content security policy on any page, and see it fail (research R4)
- [X] T012 [US3] In `frontend/vite.config.ts`, do not inline font files (research R3), and see T011 pass

## Phase 4: Polish

- [ ] T013 Start the new web image with the real API, use it, and go back to the old image (quickstart.md, steps 2 and 3)
- [ ] T014 Search the diff for real addresses and domains (constitution, principle II), push, and see CI pass

## Dependencies & Execution Order

Phases in order. T006 to T008 are one commit: the check fails in between. Phase 3 does not depend on Phase 2, and
T010 compares the versions before Phase 3 changes the stylesheet.

## Implementation Strategy

Three commits that each pass every check: Phase 1, Phase 2, Phase 3. Each can be reverted on its own.
