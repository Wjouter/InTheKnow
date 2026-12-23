# Implementation Plan: Fields keep their value after a save

**Branch**: `claude/project-thread-c5q3kt` | **Date**: 2026-12-23 | **Spec**: [spec.md](./spec.md)

## Summary

After a successful form post, SvelteKit resets the form. A browser reset goes back to the values in the HTML. Svelte sets
values on the elements themselves, so the HTML holds none, and the fields become empty. The stored value did not change,
so Svelte has no reason to set it again.

**Decision**: forms that edit stored values do not reset. `submitter()` gets an option for that. The invite form does not
reset either, but draws its fields again after a success, which gives the starting values.

**Alternatives considered**: *never reset* would leave passwords and added addresses on screen. *Giving every field its
default value in the HTML* means changing each field, and must also follow later saves. *Setting the values again after the
reset* repeats every field's rule in a second place.

## Technical Context

**Language/Version**: TypeScript 6 and Svelte 5.63, on Node 24. **Primary Dependencies**: SvelteKit 3.7; nothing new.

**Storage**: none. **Testing**: Playwright against the built server and the stub API. **Project Type**: web application,
`frontend/` only.

**Constraints**: no visible change other than the fix. **Scale/Scope**: one helper and 5 components.

There is no research.md, data-model.md, contracts folder or quickstart.md: the one decision is above, nothing is stored
and no interface changes. `npm run test:e2e` is the whole validation.

## Constitution Check

| Principle | Check | Result |
|---|---|---|
| I. Simplicity First | One option on an existing helper, passed on to an existing framework option. No dependency. | PASS |
| II. Privacy & Security | Passwords and codes are still emptied (FR-004). No server code changes. | PASS |
| Workflow: automated check | Browser checks for every form, seen to fail first (FR-005). | PASS |

## Project Structure

```text
frontend/
├── e2e/behaviour.spec.ts                                   # the checks of FR-005
└── src/
    ├── lib/enhance.svelte.ts                               # the option
    ├── lib/components/PresetEditor.svelte
    └── routes/
        ├── (settings)/settings/preferences/+page.svelte
        ├── admin/sign-up/+page.svelte                      # own submitters for settings and invites
        └── calendars/[id]/filter/+page.svelte, notifications/+page.svelte
```

## Complexity Tracking

No violations.
