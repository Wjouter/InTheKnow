# Implementation Plan: Svelte upgrade

**Branch**: `claude/project-thread-c5q3kt` | **Date**: 2026-12-23 | **Spec**: [spec.md](./spec.md)

## Summary

Move the web interface to Svelte 5.63 without a visible change, and stop building blocked fonts into the stylesheet. Three
steps, each a commit that passes CI:

1. **Tests first, on the current version** (FR-003): saving a form, the preset confirmation, a confirmation dialog, and
   the rule editor.
2. **The upgrade**: the version, and the 51 replacements of research R2.
3. **The fonts**: one build setting, and a check on every page that nothing is blocked (research R3).

## Technical Context

**Language/Version**: TypeScript 6 and Svelte 5.63, on Node 24.

**Primary Dependencies**: SvelteKit 3.7 and Vite 8.4, both unchanged. No new dependency.

**Storage**: none. No stored data or cookie changes, so there is no data-model.md.

**Testing**: Vitest, `svelte-check` with warnings as failures, and Playwright against the built server and a stub API.
Once, not committed: screenshots of every page in both versions, and the image with the real backend
([quickstart.md](./quickstart.md)).

**Target Platform**: the existing Docker image and the browsers the app supports today.

**Project Type**: web application. This feature is in `frontend/` only.

**Performance Goals**: the stylesheet of the first visit gets smaller (about 22 kB to 4 kB compressed).

**Constraints**: same settings, addresses, headers and log rules (013 contracts/server.md, unchanged, so there is no
contracts folder here); no check loosened; the content security policy stays as it is.

**Scale/Scope**: 36 components, one or two lines each, and one build setting.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Check | Result |
|---|---|---|
| I. Simplicity First | Replacements one for one. The fonts need one setting, no plugin and no copied font files. | PASS |
| I. New dependency | None. | PASS |
| II. Minimal data | Nothing new is stored. | PASS |
| II. Secrets and deployment details | Tests and documents use placeholders. | PASS |
| II. Input at the trust boundary | Server code is not touched. The content security policy is not loosened (FR-010). | PASS |
| Technology constraints | Still Svelte with SvelteKit. Svelte is MIT and pinned in the lockfile. | PASS |
| Workflow: automated check for non-trivial logic | Behaviour gets browser tests, first on the old version. Blocked resources get a check on every page. | PASS |

**Re-check after Phase 1**: still PASS.

## Project Structure

### Documentation (this feature)

```text
specs/015-svelte-upgrade/
├── spec.md
├── plan.md              # This file
├── research.md          # Decisions R1 to R4
├── quickstart.md        # How to check the result
├── checklists/
│   └── requirements.md
└── tasks.md
```

### Source Code (repository root)

```text
frontend/
├── package.json, package-lock.json   # svelte ^5.63.0
├── vite.config.ts                    # never inline fonts
├── e2e/
│   ├── fixtures.ts, api-stub.ts      # a preset that calendars follow, a refused rule
│   ├── behaviour.spec.ts             # the new checks of FR-003
│   └── contrast.spec.ts              # visits every page: also no blocked resource
└── src/
    ├── lib/components/*.svelte       # syntax only
    ├── lib/enhance.svelte.ts         # a comment
    └── routes/**/+page.svelte, +layout.svelte   # syntax only
```

**Structure Decision**: the existing layout stays. Nothing changes in `backend/`, `deploy/` or the workflows.

## Risks

| Risk | What limits it |
|---|---|
| A form behaves differently | Same framework function, now attached another way; tests on both versions |
| A style no longer applies | `svelte-check` reports unused styles; screenshots of every page in both versions |
| A later Svelte release adds a warning | The check fails on the update's own pull request, not on `main` |

## Complexity Tracking

No violations.
