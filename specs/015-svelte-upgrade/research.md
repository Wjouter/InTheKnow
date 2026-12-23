# Research: Svelte upgrade

Checked on 2026-12-23 against the installed packages, the Svelte changelog and a trial in a throwaway copy.

## R1. Versions

**Decision**: `svelte` `^5.63.0`, the newest stable version. Nothing else is updated.

**Rationale**: SvelteKit 3.7.0 and the Vite plugin accept it. A caret range ends the hold of 013 FR-014 (FR-005).

**Alternatives considered**: *`~5.63.0`* would be a hold again. *Updating the other outdated packages too* is out of
scope and would make a difference harder to trace.

## R2. Replacing the deprecated syntax

| Old | New | Places |
|---|---|---|
| `use:enhance={x}` | `{@attach enhance(x)}` | 34 |
| `class:name={x}` | an object in the `class` attribute: `class={['card', { link: href }]}` | 14 |
| `{@const x = y}` | `{const x = $derived(y)}` | 3 |

**Rationale**: these are the replacements that Svelte's warnings name. SvelteKit supports `enhance` as an attachment since
3.7.0, which is the installed version, so no wrapper is needed.

An attachment runs again when a value it reads changes. All values passed here are constant functions, so a form is
attached once, as before.

**Alternatives considered**: *`fromAction` from `svelte/attachments`* wraps the old form and is not needed. *Suppressing
the warnings* is ruled out by FR-007.

## R3. Blocked fonts

**Finding**: Vite puts files under 4 kB into the stylesheet as `data:` addresses. That catches six font files: the
`woff` copies of Lato's extended Latin set (three), both files of JetBrains Mono's extended Cyrillic set, and the
`woff2` file of its Vietnamese set. `font-src 'self'` blocks them. Chromium reports all six on every full page load,
although no page shows those characters.

**Decision**: tell Vite not to inline font files (`build.assetsInlineLimit` with a function). They become separate files,
which a browser only fetches when a page needs one.

**Alternatives considered**: *allow `data:` in `font-src`* loosens the policy (FR-010) and keeps the large stylesheet.
*Import only the Latin sets* also works, but takes four times as many import lines and drops the app's font for some
names. *`assetsInlineLimit: 0`* also stops inlining other small files, which work today.

## R4. Checking for blocked resources

**Decision**: `contrast.spec.ts` already opens every page in both languages and widths. It also collects the browser's
messages about the content security policy and expects none.

**Alternatives considered**: a separate test that opens every page again takes longer and needs the same list.
