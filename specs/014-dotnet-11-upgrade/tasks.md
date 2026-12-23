---

description: "Task list for 014 .NET 11 backend upgrade"
---

# Tasks: .NET 11 backend upgrade

**Input**: Design documents from `/specs/014-dotnet-11-upgrade/`

**Prerequisites**: plan.md, spec.md, research.md (R1 to R6), quickstart.md

**Tests**: one new test (FR-005). The existing suite is the main proof.

**Organization**: the version change cannot be split by story, so it is Phase 2. The stories check and finish the result.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: can run in parallel (different files, no dependency on an unfinished task)
- **[Story]**: US1 to US3 (setup, foundational and polish tasks have no label)

---

## Phase 1: Setup (the test on the current version)

- [ ] T001 In `backend/InTheKnow.Tests/FeedParserTests.cs`, add a test that `\\n` in an event text is read as a backslash and an n, and `\n` as a line break. Run it on .NET 10 with Ical.Net 5.2.3 and see it fail (FR-005, research R3)

---

## Phase 2: Foundational (the upgrade)

- [ ] T002 Set the target framework in `Directory.Build.props`, the package versions of research R1 in `backend/InTheKnow/InTheKnow.csproj` and `backend/InTheKnow.Tests/InTheKnow.Tests.csproj`, and regenerate both `packages.lock.json` with `dotnet restore --force-evaluate` (FR-012 to FR-014)
- [ ] T003 [P] Set the image tags to 11.0 in `backend/Dockerfile` (research R4)
- [ ] T004 [P] Set the SDK of the backend job to `11.0.x` in `.github/workflows/ci.yml`

**Checkpoint**: a locked restore and the build finish with 0 warnings, and T001 passes.

---

## Phase 3: User Story 1 - The app works as it did before (Priority: P1)

**Independent Test**: the whole suite passes on the build machine and on the system of the image.

- [ ] T005 [US1] Run the whole suite from `backend/InTheKnow.Tests/` on the build machine (SC-001)
- [ ] T006 [US1] Run the whole suite from `backend/InTheKnow.Tests/` in the SDK image, as in `specs/014-dotnet-11-upgrade/quickstart.md` (FR-006)

---

## Phase 4: User Story 2 - The operator upgrades like any other release (Priority: P1)

**Independent Test**: old image, new image and old image again all start on one database.

- [ ] T007 [P] [US2] Name the processor requirement and the command that checks it under Prerequisites and in Upgrade and rollback in `DEPLOY.md` (FR-010)
- [ ] T008 [US2] Build both images with `backend/Dockerfile` and run the upgrade and rollback of `specs/014-dotnet-11-upgrade/quickstart.md` (FR-007, FR-009)

---

## Phase 5: User Story 3 - The backend stays on current versions (Priority: P2)

**Independent Test**: the searches of quickstart.md find nothing, and no package is outdated.

- [ ] T009 [P] [US3] Name the .NET 11 SDK in `README.md` and `QUICKSTART.md` (FR-011)
- [ ] T010 [P] [US3] Change the example tag in `.specify/memory/constitution.md` to `aspnet:11.0`, with a patch version (FR-011)
- [ ] T011 [US3] Run the searches and the outdated check of `specs/014-dotnet-11-upgrade/quickstart.md` (FR-013, SC-006)

---

## Phase 6: Polish

- [ ] T012 Search the diff for real addresses and domains (constitution, principle II), then open a pull request and see CI pass
- [ ] T013 By hand, before the release: the walk at the end of `specs/014-dotnet-11-upgrade/quickstart.md`

---

## Dependencies & Execution Order

- T001 before T002, so that the test is seen to fail. T003 and T004 can be done alongside T002.
- Phases 3 and 4 need Phase 2. T007, T009 and T010 need nothing and can run in parallel.
- T013 is the maintainer's and happens after the merge.

## Implementation Strategy

One pull request. Phases 1 and 2 only work together, and nothing can be released from halfway.
