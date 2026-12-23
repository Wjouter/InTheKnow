---

description: "Task list for 013 SvelteKit 3 upgrade"
---

# Tasks: SvelteKit 3 upgrade

**Input**: Design documents from `/specs/013-sveltekit-3-upgrade/`

**Prerequisites**: plan.md, spec.md, research.md (R1 to R6), data-model.md, contracts/server.md, quickstart.md

**Tests**: included. FR-006 to FR-008 ask for them. They come first and run on the current version before anything else
changes.

**Organization**: the upgrade itself cannot be split by story: the app only builds when all of it is done. So the tests
that protect US1 are Phase 2, the upgrade is Phase 3 (US1), and US2 and US3 check and finish the result.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: can run in parallel (different files, no dependency on an unfinished task)
- **[Story]**: US1 to US3 (setup, foundational and polish tasks have no label)
- Paths are from the repository root. All code is in `frontend/`.

---

## Phase 1: Setup (test the server that ships)

- [X] T001 In `frontend/playwright.config.ts`, start the built server with `node build` instead of `vite preview`, with `PORT`, `ORIGIN`, `ADDRESS_HEADER`, `XFF_DEPTH` and `API_URL` as in `deploy/compose.yaml`, and send an `X-Forwarded-For` header with a documentation address on every request (FR-008, research R6)
- [X] T002 In `frontend/e2e/api-stub.ts`, choose extra answers from the start of the session token: `locked-`, `student-` and `down-` for refused admin pages, `gone-` for a history that cannot be loaded, `stepup-` for a password change that first needs `POST /api/me/reauthenticate`. Also answer sign-in, new recovery codes and a new shareable invite (research R6)

**Checkpoint**: the 186 existing browser tests pass against `node build`.

---

## Phase 2: Foundational (behaviour tests on the current version)

**⚠️ CRITICAL**: these must pass on SvelteKit 2 and be committed before Phase 3 starts (FR-007).

- [X] T003 Create `frontend/e2e/behaviour.spec.ts` with the history card tests: opens over the feed with its own address; closes with Back, Escape, the button and a click outside, with focus back on the change; the "show all" switch on the card and on the page; reload; Forward (US1-1, US1-2)
- [X] T004 In `frontend/e2e/behaviour.spec.ts`, add: step-up with a wrong and then the right password (US1-4); the notice after removing a calendar, once (US1-5); the warnings before leaving recovery codes and an invite link (US1-6)
- [X] T005 In `frontend/e2e/behaviour.spec.ts`, add: each error page, opened directly and through a link in the app (US1-7); sign-in, saving preferences and changing language without JavaScript (US1-9); a form from another site is refused (US2-2)
- [X] T006 Run `npm run check`, `npm test`, `npm run build` and `npm run test:e2e` in `frontend/` and commit

**Checkpoint**: the current version is covered. Everything after this is judged by these tests.

---

## Phase 3: User Story 1 - The app works as it did before (Priority: P1) 🎯 MVP

**Goal**: the app runs on SvelteKit 3 and behaves the same.

**Independent Test**: the unchanged tests of Phase 2 pass.

### Tests for User Story 1

- [X] T007 [US1] In `frontend/e2e/behaviour.spec.ts`, add the two checks for today's defects: the error page for a history that cannot be loaded (US1-3), and the card that stays open when another tab changes the theme. See both fail before T008 (FR-007)

### Implementation for User Story 1

- [X] T008 [US1] In `frontend/package.json`, set the versions of research R1, remove the `cookie` override and add the `#lib` imports; update `frontend/package-lock.json` with `npm install`, without updating anything else
- [X] T009 [US1] Move `frontend/svelte.config.js` into `frontend/vite.config.ts` with typed CSP sources, delete it, and let `frontend/tsconfig.json` extend `$app/tsconfig` with its own `include` and `exclude` (research R2)
- [X] T010 [US1] Create `frontend/src/env.ts` with an optional `API_URL` and use it in `frontend/src/lib/server/api.ts` (contracts/server.md § Settings)
- [X] T011 [US1] Rewrite every `$lib` import in `frontend/src/` to `#lib` with a file extension, with a one-time script that is not committed; import the hook types from `@sveltejs/kit/hooks` and the form types from `$app/forms` (research R2)
- [X] T012 [US1] Use `error(status, message, { kind })` in `frontend/src/lib/server/api.ts`, `calendar.ts`, `presets.ts`, `frontend/src/routes/admin/+layout.server.ts` and `frontend/src/routes/changes/[id]/+page.server.ts`
- [X] T013 [US1] Replace `pushState`, `replaceState` and `invalidateAll` with shallow `goto` and `refreshAll` in `frontend/src/lib/components/Feed.svelte`, `History.svelte`, `frontend/src/routes/+layout.svelte`, `frontend/src/lib/theme.ts` and `enhance.svelte.ts` (research R4)
- [X] T014 [US1] Adjust the expected values in `frontend/src/lib/enhance.test.ts` and `frontend/src/routes/changes/[id]/page.server.test.ts` (research R2)

**Checkpoint**: check, unit tests, build and all browser tests pass, T007 included.

---

## Phase 4: User Story 2 - The operator upgrades like any other release (Priority: P1)

**Goal**: same settings, same log rules, working image.

**Independent Test**: the image starts with the shipped settings and its log follows contracts/server.md.

### Tests for User Story 2

- [X] T015 [US2] In `frontend/src/hooks.server.test.ts`, test `handleError`: nothing is logged for an `app` error, also not the email address in it; one line for a `framework` and for an unexpected error, with a readable description (FR-010, FR-011)

### Implementation for User Story 2

- [X] T016 [US2] Make `handleError` in `frontend/src/hooks.server.ts` follow `kind` (research R3, contracts/server.md § Log lines)
- [X] T017 [US2] Build the old and the new web image with `frontend/Dockerfile`, run the browser tests against both, compare their logs, and check that cookies set by one version work in the other (FR-002, FR-009)
- [X] T018 [US2] Search `DEPLOY.md`, `README.md` and `QUICKSTART.md` for anything the upgrade makes wrong and correct it (FR-012)

**Checkpoint**: the image can replace the old one and be replaced by it.

---

## Phase 5: User Story 3 - The project can take updates again (Priority: P2)

**Goal**: clean installation, strict checks, no known vulnerabilities.

**Independent Test**: the automated checks of quickstart.md, from a clean checkout.

- [X] T019 [US3] From a clean checkout of `frontend/`, run `npm ci`, `npm audit`, the check, the tests and the build. Confirm 0 conflicts, vulnerabilities, warnings and deprecation messages, and the empty searches of quickstart.md (FR-016 to FR-018)
- [X] T020 [US3] Compare `frontend/package-lock.json` with the old one: only packages the upgrade needs changed, and every new license is GPL-3.0-compatible (FR-017)

---

## Phase 6: Polish

- [X] T021 Search the diff for real addresses and domains (constitution, principle II), then open a pull request and see CI pass
- [X] T022 By hand, before the release: the walk with the real backend and the rollback of `quickstart.md`

---

## Dependencies & Execution Order

- Phase 1, then 2, then 3. Phase 3 must not start before T006 is committed.
- T008 to T014 are done in order. The app does not build in between.
- T015 needs T008. T016 follows T015. T017 needs Phase 3 and T016.
- Phase 5 needs Phase 4. T022 is the maintainer's and can happen after the merge, before the release.

## Parallel Opportunities

Few, because the upgrade is one change. T018 can run next to T015 to T017, and T020 next to T019.

## Implementation Strategy

Two commits that each pass every check: Phases 1 and 2, then Phases 3 to 5. Nothing can be released from halfway
Phase 3. If the upgrade has to be reverted, the tests of the first commit stay.
