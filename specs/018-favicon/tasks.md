---

description: "Task list for 018 App icon"
---

# Tasks: App icon

**Input**: Design documents from `/specs/018-favicon/`

**Prerequisites**: plan.md, spec.md, research.md (R1 to R3)

**Tests**: included (SC-004).

## Phase 1: Both stories

The two stories share the design and the page head, so they are built together.

- [X] T001 [US1] [US2] Draw at least three designs and compare them at 16 pixels, in light and dark tabs (SC-002)
- [X] T002 [US1] [US2] In `frontend/e2e/icon.spec.ts`, expect the icon links and files for a visitor, and see it fail
- [X] T003 [US1] [US2] Add `favicon.svg`, `favicon.ico` and `apple-touch-icon.png` to `frontend/static/` (research R2, R3)
- [X] T004 [US1] [US2] Link to them in `frontend/src/app.html`
- [X] T005 [US1] Remove the `/favicon.ico` answer from `frontend/src/hooks.server.ts`

## Phase 2: Polish

- [X] T006 Run every frontend check, look at the icon in a browser, and search the diff for real addresses and domains (constitution, principle II)
- [X] T007 The maintainer confirms the design (SC-002)
- [ ] T008 By hand, after the release: add the app to a phone's Home Screen, and open an unsubscribe link and look at its tab

## Dependencies & Execution Order

In order. T007 can change the files of T003 only.
