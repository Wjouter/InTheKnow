# Implementation Plan: Mobile web notifications and InTheKnow as an app

**Branch**: `claude/project-thread-m4jd8c` | **Date**: 2026-12-25 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/019-web-push-notifications/spec.md`

## Summary

- **A device is a second channel type** next to email, in the place 003 made for it. Filters, combining, retries and
  delivery status are not touched. Its delivery address sits in a table of its own and never leaves the server (R2).
- **Sending** uses .NET's own cryptography, checked against the example in the standard (R1). The server only sends to the
  four known delivery services (R5).
- **Stopping** is done by the database: a device hangs on its session, so ending the session removes it, whichever code does
  that. Only the clean-up of unused sessions lets go of the device first (R3).
- **The text** says what changed on every line, so that a long press shows it without opening the app (R8).
- **In the browser**: one small script shows the notification and opens it (R9). A manifest and icons make InTheKnow an app
  (R10). One tested function decides what this device can do, which drives the page, the guide and the hints (R11).
- **The operator** makes one key with a new command. Without it, nothing changes for anybody (R13).

## Technical Context

**Language/Version**: C# on .NET 11; TypeScript with Svelte 5 / SvelteKit 3; one plain JavaScript file for the browser.

**Primary Dependencies**: none new.

**Storage**: PostgreSQL 18. Migration `008_web_push.sql`: one table, one trigger, one changed trigger function. See
[data-model.md](./data-model.md).

**Testing**: xUnit, Vitest, Playwright, and by hand on real phones ([quickstart.md](./quickstart.md), research R14).

**Target Platform**: Android (Chrome, Samsung Internet) and iPhone/iPad (16.4 or later, from the Home Screen) first and equally;
browsers on computers after that. The server as deployed today.

**Project Type**: web application (SvelteKit frontend, .NET API).

**Performance Goals**: a change on a phone within 10 minutes (SC-001). 1,000 devices in one batch within a few minutes (R7).

**Constraints**: at most 4 KB per message; permission only in a tap; every message visible; the server must be able to reach
the four services over HTTPS; the content security policy stays as strict as it is.

**Scale/Scope**: about 5 new and 9 changed backend files, 9 new and 12 changed frontend files, and the deployment files.

## Constitution Check

| Principle | Check | Result |
|---|---|---|
| I. Simplicity First | Reuses 003's channels, notifier and texts. No queue, service or second sender. No offline support, badges or actions. | PASS |
| I. No new dependency | None (R1). | PASS |
| II. Minimal data | Six stored fields, each justified in [data-model.md](./data-model.md). Hint dismissals stay in the browser. | PASS |
| II. Secrets | The key comes from the environment, is never logged, and the example file has it empty. Delivery addresses are never logged or returned. | PASS |
| II. Validate at trust boundary | Address, host, key sizes and curve point are checked on the server; private addresses are refused when connecting (R5). | PASS |
| II. Escaped output | A notification is plain text by definition. The worker opens only paths of this site. | PASS |
| II. No hand-rolled crypto | Platform primitives, in the order of a published standard, with its example as a test (R1). Sessions stay as they are. | PASS |
| Technology constraints | .NET, PostgreSQL, SvelteKit. Limits and one-account-per-device are database rules. | PASS |
| Automated checks | Encryption, address rules, ending sessions, device support and texts all have tests. | PASS |

**Post-design re-check**: still PASS. Two things to watch while building: every account-wide sign-out must use the shared
helper (R3), and the table of browsers (R11) is the only place that looks at a browser's name.

## Project Structure

### Documentation (this feature)

```text
specs/019-web-push-notifications/
├── plan.md, research.md, data-model.md, quickstart.md
├── contracts/api.md       # routes, fields, configuration
├── contracts/device.md    # message, worker, page states, guide, hints
└── tasks.md               # the work, by user story
```

### Source Code (repository root)

```text
backend/InTheKnow/
├── Migrations/008_web_push.sql   # NEW
├── WebPushChannel.cs             # NEW: IChannelType, encryption, signature, answers, text of a notification
├── Devices.cs                    # NEW: turn on, link, and the rules of R4
├── PublicOnly.cs                 # NEW: the connection guard, moved out of Fetcher.cs
├── ChangeText.cs                 # NEW: how a change reads, moved out of EmailChannel.cs, shared by both
├── Fetcher.cs                    # uses PublicOnly
├── Accounts.cs, AccountApi.cs    # one helper ends all sessions and devices; clean-up lets go of devices first
├── Channels.cs                   # list with name and current; 30-day clean-up of failing devices; no confirmation
├── NotificationApi.cs            # the two device routes, publicKey, current
├── Settings.cs, Program.cs       # the key, make-push-key, registration
└── Texts.cs                      # notification texts, English and Dutch

backend/InTheKnow.Tests/
├── WebPushChannelTests.cs, DeviceTests.cs, FakePush.cs   # NEW
└── DeliveryTests.cs, SettingsTests.cs, OwnershipTests.cs and others   # extended

frontend/
├── static/manifest.webmanifest, push-worker.js, three icons       # NEW
├── src/lib/device.ts (+ test)          # NEW: what this device can do (R11)
├── src/lib/push.ts                     # NEW: turn on, link, cancel
├── src/lib/components/AppSteps.svelte  # NEW: the steps, shared by the guide and the Notifications page
├── src/lib/components/AppHint.svelte   # NEW: both hints
├── src/routes/(settings)/settings/app/+page.svelte               # NEW: the guide
├── src/routes/(settings)/notifications/device/+server.ts         # NEW: passes turn on and link to the API
├── src/routes/(settings)/notifications/     # devices and addresses apart, the states of contracts/device.md
├── src/routes/(settings)/+layout.svelte     # the App tab
├── src/routes/+layout.svelte, src/app.html  # hint, link on load, manifest
├── src/lib/components/Header.svelte, nav.ts  # cancel on sign-out; the tab counts as settings
├── src/routes/admin/email/                  # a readable name for the new type
├── src/lib/codes.ts, src/lib/i18n/en.ts, nl.ts
└── e2e/push.spec.ts (NEW), playwright.config.ts, fixtures.ts, api-stub.ts

deploy/compose.yaml, deploy/env.example, DEPLOY.md   # PUSH_PRIVATE_KEY, the command, the four outside addresses
specs/003, 004, 005                                  # short pointers to 019 where it changes them
```

**Structure Decision**: the existing layout. The device code gets files of its own because `Channels.cs` and `Accounts.cs` are
already large.

## Order of building

1. **Server**: migration, sending, turning on, stopping. Testable without a phone.
2. **Notifications page and script**: user stories 1, 3 and 4 work on Android and computers.
3. **App, guide and hints**: user stories 2 and 5; iPhones work from here.
4. **Deployment files and guide**, then the walk on real phones.

All of it goes out in one release (FR-001a).

## Complexity Tracking

No violations. Nothing to justify.
