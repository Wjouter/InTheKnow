# Implementation Plan: SvelteKit 3 upgrade

**Branch**: `claude/project-thread-756b91` | **Date**: 2026-12-23 | **Spec**: [spec.md](./spec.md)

## Summary

Move the web interface to SvelteKit 3.7, adapter-node 6, TypeScript 6, Vite 8.4 and Svelte 5.61, without a visible change
for students or a changed setting for the operator. It takes two steps, each a commit that passes CI:

1. **Tests first, on the current version.** One new browser test file covers the behaviour that the upgrade touches and
   that has no test today. The browser tests start the server that is really shipped (research R6).
2. **The upgrade.** Packages, configuration, imports, and a few hand-written changes (research R1 and R2). `handleError`
   keeps expected refusals out of the log (research R3).

The whole change was tried in a throwaway copy, including the Docker image, and passed every check.

## Technical Context

**Language/Version**: TypeScript 6 and Svelte 5.61, on Node 24. The .NET backend is not touched.

**Primary Dependencies**: SvelteKit 3, adapter-node 6, Vite 8.4. No new direct dependency.

**Storage**: none. The existing cookies stay as they are ([data-model.md](./data-model.md)).

**Testing**: Vitest, `svelte-check` with warnings as failures, and Playwright against the built server and a stub API. By
hand: the image with the real backend, and a rollback ([quickstart.md](./quickstart.md)).

**Target Platform**: the existing Docker image (`node:24-alpine`) and the browsers the app supports today.

**Project Type**: web application. This feature is in `frontend/` only.

**Performance Goals**: no slower pages and no larger image. The trial image was 302 MB, against 301 MB now.

**Constraints**: the same settings, addresses, headers and log rules ([contracts/server.md](./contracts/server.md)); no
check loosened; no personal data in the log.

**Scale/Scope**: about 120 files. Nearly all change only their import lines. About 12 need a hand-written change.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Check | Result |
|---|---|---|
| I. Simplicity First | No new feature, layer or setting. The import script is used once and not committed. New framework options stay at their defaults. | PASS |
| I. New dependency | No new direct dependency. One new indirect package that is part of adapter-node; more than 40 go. | PASS |
| II. Minimal data | Nothing new is stored. | PASS |
| II. Secrets and deployment details | Tests and documents use `example.com` and `203.0.113.x`. | PASS |
| II. Input at the trust boundary | The request check in `hooks.server.ts`, `safeNext` and the content security policy stay and are tested. | PASS |
| II. No leaks | Refusal bodies can hold an email address and are never logged (R3). Known vulnerabilities go from 3 packages to 0. | PASS |
| Technology constraints | Still Svelte with SvelteKit. Licenses of the new versions are MIT, BSD-3-Clause and Apache-2.0. Pinned in the lockfile. | PASS |
| Workflow: automated check for non-trivial logic | The new rule in `handleError` gets a unit test. The behaviour gets browser tests, first on the old version. | PASS |

**Re-check after Phase 1**: still PASS. The design added nothing that needs an exception.

## Project Structure

### Documentation (this feature)

```text
specs/013-sveltekit-3-upgrade/
├── spec.md
├── plan.md              # This file
├── research.md          # Decisions R1 to R6
├── data-model.md        # The cookies that must survive
├── quickstart.md        # How to check the result
├── contracts/
│   └── server.md        # Settings, request rules, log lines
├── checklists/
│   └── requirements.md
└── tasks.md             # Made by /speckit-tasks, not here
```

### Source Code (repository root)

```text
frontend/
├── package.json, package-lock.json     # versions, #lib imports, cookie override removed
├── svelte.config.js                    # DELETED, moved into vite.config.ts
├── vite.config.ts                      # SvelteKit settings, typed CSP sources
├── tsconfig.json                       # extends $app/tsconfig, own include and exclude
├── playwright.config.ts                # start `node build` instead of `vite preview` (step 1)
├── e2e/
│   ├── api-stub.ts                     # answers for refusals, step-up, one-time codes (step 1)
│   └── behaviour.spec.ts               # NEW: history card, step-up, notices, warnings, error pages (step 1)
└── src/
    ├── env.ts                          # NEW: declares API_URL, optional
    ├── hooks.server.ts                 # handleError by kind; type imports
    ├── hooks.server.test.ts            # + handleError cases
    ├── lib/
    │   ├── theme.ts                    # refreshAll
    │   ├── enhance.svelte.ts           # refreshAll; type imports
    │   ├── enhance.test.ts             # results with location
    │   ├── server/api.ts               # API_URL; error()
    │   ├── server/calendar.ts, presets.ts          # error()
    │   └── components/Feed.svelte, History.svelte  # goto with shallow
    ├── routes/+layout.svelte           # refreshAll; goto with shallow
    ├── routes/admin/+layout.server.ts, changes/[id]/+page.server.ts   # error()
    ├── routes/changes/[id]/page.server.test.ts     # body with status
    └── everything else that imports $lib           # import lines only
```

**Structure Decision**: the existing layout stays. Nothing changes in `backend/`, `deploy/`, the Dockerfile or the
workflows.

## Risks

| Risk | What limits it |
|---|---|
| A behaviour without a test changes | Tests come first and run on both versions; the manual walk uses the real backend |
| A newer SvelteKit 3 than the tried one behaves differently | The implementation runs every check again, and the lockfile pins the result |
| A security fix for Svelte appears only in 5.62 or later | The follow-up spec goes first (FR-014) |
| The dark email spec (012) is merged in between | It touches the Preferences page, its test, `codes.ts`, the dictionaries and `e2e/fixtures.ts`. Only their import lines overlap with this work, so conflicts are small |

## Complexity Tracking

No violations.
