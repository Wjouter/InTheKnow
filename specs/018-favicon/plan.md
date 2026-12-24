# Implementation Plan: App icon

**Branch**: `claude/project-thread-b12322` | **Date**: 2026-12-24 | **Spec**: [spec.md](./spec.md)

## Summary

Add one icon in three file formats to the web interface and link to it from every page (research R2).

## Technical Context

**Language/Version**: TypeScript 6, Svelte 5 and SvelteKit 3. Nothing depends on the versions.

**Primary Dependencies**: unchanged.

**Storage**: none, so there is no data-model.md. No API changes either, so there are no contracts.

**Testing**: Playwright against the built server, and a look at the icon in a browser.

**Target Platform**: unchanged.

**Project Type**: web application.

**Constraints**: the content security policy stays as it is (`img-src 'self'`, FR-006).

**Scale/Scope**: three files, three lines in `app.html`, and one line less in `hooks.server.ts`.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Check | Result |
|---|---|---|
| I. Simplicity First | Static files. No manifest, dependency or build step. | PASS |
| II. Privacy | The icon comes from the app's own server. Nothing is stored. | PASS |
| II. Secrets and deployment details | None. | PASS |
| Workflow: automated check | A browser test fails if an icon is missing or sent through the sign-in gate. | PASS |

**Re-check after Phase 1**: still PASS.

## Project Structure

```text
frontend/static/favicon.svg, favicon.ico, apple-touch-icon.png
frontend/src/app.html               # the links
frontend/src/hooks.server.ts        # the 404 goes away
frontend/e2e/icon.spec.ts
```

## Complexity Tracking

No violations.
