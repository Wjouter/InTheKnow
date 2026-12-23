---

description: "Task list for 017 fields keep their value after a save"
---

# Tasks: Fields keep their value after a save

**Input**: spec.md and plan.md in `/specs/017-keep-saved-values/`

## Phase 1: User Story 1 - What I saved stays on screen (Priority: P1) 🎯 MVP

- [X] T001 [US1] In `frontend/e2e/behaviour.spec.ts`, save every form of the list twice: the fields stay as they were and both requests are the same. Check that a form that adds something and a password field are still emptied. See the first fail
- [X] T002 [US1] Add a `reset` option to `submitter()` in `frontend/src/lib/enhance.svelte.ts`
- [X] T003 [US1] Use it in `frontend/src/lib/components/PresetEditor.svelte`, `frontend/src/routes/(settings)/settings/preferences/+page.svelte`, `frontend/src/routes/calendars/[id]/notifications/+page.svelte`, `frontend/src/routes/calendars/[id]/filter/+page.svelte` and for the settings in `frontend/src/routes/admin/sign-up/+page.svelte`

## Phase 2: User Story 2 - The invite form is ready for the next invite (Priority: P2)

- [X] T004 [US2] In `frontend/e2e/behaviour.spec.ts`, create an invite of each kind and compare the form with a fresh page. See it fail
- [X] T005 [US2] In `frontend/src/routes/admin/sign-up/+page.svelte`, draw the invite fields again after a success

## Phase 3: Polish

- [X] T006 Run every check in `frontend/`, search the diff for real addresses, open a pull request and see CI pass

## Dependencies & Execution Order

T001 before T002, T004 before T005. T005 needs T002.
