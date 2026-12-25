---

description: "Task list for 019 Mobile web notifications and InTheKnow as an app"
---

# Tasks: Mobile web notifications and InTheKnow as an app

**Input**: Design documents from `/specs/019-web-push-notifications/`

**Prerequisites**: plan.md, spec.md, research.md (R1–R14), data-model.md, contracts/api.md, contracts/device.md, quickstart.md

**Tests**: Included. The constitution asks for an automated check of non-trivial logic; research R14 names them.

**Organization**: by user story. The server part is shared by all stories, so it is Phase 2. US1 is the first notification,
US2 and US5 share the steps, US3 and US4 are managing and stopping, US6 (computers) comes last.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: can run in parallel (different files, no dependency on an unfinished task)
- **[Story]**: US1 to US6 from spec.md

---

## Phase 1: Setup

None needed: no new project, dependency or tool.

---

## Phase 2: Foundational (blocks every story)

**Purpose**: the table, the key, and a sender that is proven against the standard.

- [X] T001 [P] Create backend/InTheKnow/Migrations/008_web_push.sql: table `push_device` with the constraints of data-model.md for `push_device.channel_id`, `push_device.session_id`, `push_device.endpoint`, `push_device.endpoint_hash`, `push_device.p256dh`, `push_device.auth` and `push_device.name`; the trigger that deletes the `channel` with its device; `channel_limit_check()` counting per type (data-model.md § `channel`: `channel.type`, `channel.target`, `channel.status`)
- [X] T002 [P] Move the private-address check and the connect callback from backend/InTheKnow/Fetcher.cs to backend/InTheKnow/PublicOnly.cs, used by both senders, with no change in behaviour (R5)
- [X] T003 [P] In backend/InTheKnow/Settings.cs add `Notifications:WebPush:PrivateKey` with the rules of contracts/api.md § Configuration, and in backend/InTheKnow/Program.cs the command `make-push-key` and the registrations (R13); tests in backend/InTheKnow.Tests/SettingsTests.cs
- [X] T004 [P] Add the notification texts to backend/InTheKnow/Texts.cs in English and Dutch (contracts/device.md § Message)
- [X] T005 Create backend/InTheKnow/WebPushChannel.cs: encryption and signature (R1), allowed hosts (R5), answers and the one-minute pause per host (R6), no rate limit (R7), and the text of a notification (R8). It shares the value and date formatting with backend/InTheKnow/EmailChannel.cs instead of copying it (depends on T001–T004)
- [X] T006 Create backend/InTheKnow.Tests/FakePush.cs (a delivery service that decrypts what it gets) and backend/InTheKnow.Tests/WebPushChannelTests.cs: the RFC 8291 example, the signature checked with the public key, every answer of R6, the host rules, and every row and line of contracts/device.md § Message (FR-006: what changed per line, equal lines together) with cutting and odd characters, in both languages (depends on T005)

**Checkpoint**: a message can be sent to a device that is in the database.

---

## Phase 3: User Story 1 – Get a change on my phone (P1) 🎯 MVP

**Goal**: turn notifications on on this device, get a change, and open it with a tap.

**Independent Test**: spec.md US1, with quickstart.md § On your computer.

- [X] T007 [US1] Create backend/InTheKnow/Devices.cs with turning on (contracts/api.md § `POST /api/me/devices`: replace this session's device and any device with this address, first notification within the test limit), and add the route, `publicKey` and `current` to backend/InTheKnow/NotificationApi.cs and the device's name to backend/InTheKnow/Channels.cs (FR-003a, FR-004, FR-022)
- [X] T008 [US1] Create backend/InTheKnow.Tests/DeviceTests.cs: turning on, twice, on another account, the separate limits, every refusal, and no address or key in any response (depends on T007)
- [X] T009 [US1] Run 003's delivery suite over the new type: add it to `Types` in backend/InTheKnow.Tests/DeliveryTests.cs (SC-004), and check responses and log lines for a delivery address in backend/InTheKnow.Tests/DeviceTests.cs (SC-006)
- [X] T010 [P] [US1] Create frontend/static/push-worker.js (contracts/device.md § `push-worker.js`)
- [X] T011 [P] [US1] Create frontend/src/lib/device.ts and frontend/src/lib/device.test.ts: what this device can do, with the table of browsers (R11)
- [X] T012 [US1] Create frontend/src/lib/push.ts (turn on, link, cancel) and frontend/src/routes/(settings)/notifications/device/+server.ts, which passes both to the API (depends on T007, T011)
- [X] T013 [US1] On frontend/src/routes/(settings)/notifications/ add the section for this device with the button, the failures and "not available" (contracts/device.md § Notifications page), and its texts in frontend/src/lib/codes.ts, frontend/src/lib/i18n/en.ts and nl.ts (depends on T010, T012)
- [X] T014 [US1] Extend frontend/e2e/api-stub.ts and fixtures.ts and create frontend/e2e/push.spec.ts, and frontend/e2e/push-worker.spec.ts with the full Chromium: turn on, a delivered message shows, a tap opens the page, and no page asks for permission by itself (FR-002, R14)

**Checkpoint**: works on Android and computers.

---

## Phase 4: User Story 5 – Set up InTheKnow as an app (P1)

**Goal**: InTheKnow opens from its own icon, and the app leads the student there.

**Independent Test**: spec.md US5.

- [X] T015 [P] [US5] Create frontend/static/manifest.webmanifest and the 192, 512 and maskable icons from spec 018's drawing, and link the manifest in frontend/src/app.html (R10)
- [X] T016 [US5] Create frontend/src/lib/components/AppSteps.svelte: the steps per kind of device (R12), including the install button (FR-030), with texts in both languages
- [X] T017 [US5] Create the guide frontend/src/routes/(settings)/settings/app/+page.svelte, its tab in frontend/src/routes/(settings)/+layout.svelte (FR-029, FR-031) (depends on T016)
- [X] T018 [US5] Create frontend/src/lib/components/AppHint.svelte with both hints and show it from frontend/src/routes/+layout.svelte (FR-027, FR-028, FR-032) (depends on T011, T017)
- [X] T019 [US5] In frontend/e2e/push.spec.ts check the manifest, the guide per device, and that hints appear only where FR-027 and FR-032 allow and never after dismissing (SC-010) (depends on T018)
- [X] T020 [US5] Check that every page has a way back or on without the browser's back button, and fix what does not (FR-005)

---

## Phase 5: User Story 2 – Be told how to turn it on (P1)

**Goal**: the Notifications page shows what applies to this device.

**Independent Test**: spec.md US2.

- [X] T021 [US2] On frontend/src/routes/(settings)/notifications/ add the remaining states of contracts/device.md § Notifications page: Home Screen steps, not supported with the reason, permission refused, and the link to the guide (FR-011 to FR-013, FR-033) (depends on T013, T016)
- [X] T022 [US2] In frontend/e2e/push.spec.ts check each state in both languages, both themes and at 320 pixels (SC-008) (depends on T021)

---

## Phase 6: User Story 3 – Manage my devices (P2)

**Goal**: devices listed next to email addresses, with the same actions.

**Independent Test**: spec.md US3.

- [X] T023 [US3] Refuse a confirmation and a generic add for a device in backend/InTheKnow/Channels.cs, with tests in backend/InTheKnow.Tests/DeviceTests.cs, along with pause, resume, test and remove from another session (contracts/api.md § Changed)
- [X] T024 [US3] Split the list on frontend/src/routes/(settings)/notifications/ into devices and email addresses, with "This device", the actions per status, texts that speak of a device, and the note that email keeps coming (FR-015, FR-016); correct the limit text
- [X] T025 [P] [US3] Give the new type a readable name on frontend/src/routes/admin/email/ (FR-026)

---

## Phase 7: User Story 4 – Notifications stop when they should (P2)

**Goal**: no notification outlives the use of a device.

**Independent Test**: spec.md US4.

- [X] T026 [US4] In backend/InTheKnow/Accounts.cs and AccountApi.cs send the six account-wide places through one helper, and let the clean-up of unused sessions keep the device (R3)
- [X] T027 [US4] Add linking to backend/InTheKnow/Devices.cs and its route (contracts/api.md § `POST /api/me/devices/link`, R4), and the 30-day clean-up of failing devices to backend/InTheKnow/Channels.cs (FR-020)
- [X] T028 [US4] In backend/InTheKnow.Tests/DeviceTests.cs test every way of FR-017 and FR-018 to end a session, disuse, the four cases of R4, a gone device and its clean-up (SC-005) (depends on T026, T027)
- [X] T029 [US4] In the frontend call link once per page load from frontend/src/routes/+layout.svelte, and cancel the subscription before each sign-out form is sent (frontend/src/lib/components/Header.svelte, frontend/src/routes/+error.svelte) (depends on T012, T027)

---

## Phase 8: User Story 6 – On a computer (P3)

**Goal**: the same button works on a computer, without hints.

- [X] T030 [US6] In frontend/e2e/push.spec.ts check that a computer gets the button and no hint (depends on T018, T021)

---

## Phase 9: Polish

- [X] T031 [P] Add `PUSH_PRIVATE_KEY` to deploy/compose.yaml and deploy/env.example, and to DEPLOY.md how to make and keep it and the four outside addresses (FR-025)
- [X] T032 [P] Add short pointers to 019 in specs 003, 004 and 005 where it changes them
- [X] T033 Run the whole stack: API, database, built frontend and Chromium: turn on, take over by another account, sign out, and no address in the logs. The delivery itself needs the browser makers' servers, so it is part of T035
- [X] T034 Run all backend and frontend tests, review the diff against the constitution, and search it for secrets and addresses
- [ ] T035 Walk quickstart.md § Real phones on an iPhone and an Android phone, and correct the button names in the steps. **By Wouter, before the release** (FR-001a)

---

## Dependencies

- Phase 2 blocks everything. T001–T004 are independent of each other.
- US1 comes first. US5 needs only T011 of US1. US2 needs US1 and T016. US3 needs US1. US4 needs T007 and T012. US6 needs US2 and US5.
- T026 can be done straight after T001.

## Parallel examples

- Phase 2: T001, T002, T003, T004.
- US1: T010 and T011 next to T007.
- Polish: T031 and T032.

## Implementation strategy

US1 is the smallest thing that works, on Android and computers. It is not released alone: FR-001a asks for iPhones at the same
time, which need US5 and US2, and a notification must stop when it should (US4). So all phases go out together, built in the
order server, page, app, deployment (plan.md).
