# Research: SvelteKit 3 upgrade

Everything here was tried on 2026-12-23 in a throwaway copy, with a stub API. Nothing in this repository was changed.
The upgraded copy passed `npm run check`, the 241 unit tests, the 186 existing browser tests and 18 new ones. The
browser tests ran against the built Docker images. The real backend was not part of the trial.

## R1. Which versions

**Decision**: change only these packages, and let the lockfile follow.

| Package | Now | Target | Range in `package.json` |
|---|---|---|---|
| `@sveltejs/kit` | 2.70.3 | 3.7.0 or newer 3.x | `^3.7.0` |
| `@sveltejs/adapter-node` | 5.5.7 | 6.0.8 or newer 6.x | `^6.0.8` |
| `typescript` | 5.9.3 | 6.0.3 | `^6.0.3` |
| `vite` | 8.3.5 | 8.4.5 or newer 8.x | `^8.4.5` |
| `svelte` | 5.57.1 | 5.61.1 | `~5.61.1` |

The `overrides` entry for `cookie` is removed. `@sveltejs/vite-plugin-svelte` 7, `vitest`, `svelte-check` and the other
packages stay as they are.

**Rationale**:

- SvelteKit 3 is stable since [1 October 2026](https://svelte.dev/blog/sveltekit-3-is-here). It asks for Node 22.17,
  Svelte 5.57.1, Vite 8.0.12, `vite-plugin-svelte` 7 and TypeScript 6. The project uses Node 24.
- adapter-node 5 only accepts SvelteKit 2. That is why Dependabot pull request 35 fails at `npm ci`.
- `npm audit` reports 0 vulnerabilities with these versions. With the current ones it reports 3 packages.
- `~5.61.1` is the hold of FR-014. Svelte 5.62 reports 51 deprecations in this code, and `npm run check` fails on
  warnings.
- SvelteKit 3 needs `cookie` 2. With the override in place the build succeeds, and the server then fails on requests with
  `parseCookie is not a function`. The override was a security fix for the 0.6 version that SvelteKit 2 uses.
- The lockfile gets smaller: Rollup and its plugins go. One package is new, `@sveltejs/adapter-server` (MIT), which is
  part of adapter-node.

**Alternatives considered**:

- *TypeScript 7*: SvelteKit 3 accepts 7.1. It is a second major step that this upgrade does not need.
- *`npm update` for everything*: the spec leaves unrelated updates out, and they would blur the cause of a failure.
- *Loosen the check so warnings pass and take Svelte 5.62*: FR-014 and User Story 3 rule this out.

## R2. How to change the code

**Decision**: use the official tool (`npx sv migrate sveltekit-3`) only for the configuration tasks `package-json`,
`tsconfig`, `svelte-config` and `environment`. Rewrite the imports with a one-time script that is not committed. Edit the
few remaining places by hand. Do not commit the tool's other changes under `src/`.

**Rationale**: the tool's code tasks also reprint every file they touch. In the trial they turned `{variant}` into
`variant={variant}` and split one-line tags, in files where only an import had to change. The project has no formatter
that would undo it. With the script, 118 files change by one or a few lines each and the diff can be reviewed.

**What changes**:

| What | Where | Why |
|---|---|---|
| Settings move from `svelte.config.js` to `sveltekit({...})` in `vite.config.ts`; the old file is deleted | config | `svelte.config.js` is no longer read |
| `tsconfig.json` extends `$app/tsconfig`, includes `src`, `vite.config.ts` and `e2e`, excludes `e2e/api-stub.ts` | config | replaces the `typescript.config` function; the stub uses Node types the project does not have |
| `botCheckScripts` gets a precise type | `vite.config.ts` | the CSP sources are typed more strictly |
| `imports` in `package.json`: `#lib` and `#lib/*` | config | replaces the `$lib` alias |
| `$lib/x` becomes `#lib/x.ts` or `#lib/x/index.ts` | about 115 files | file extensions are now required |
| `$env/dynamic/private` becomes `$app/env/private`, with `API_URL` declared in the new `src/env.ts` | `lib/server/api.ts` | the old module is deprecated |
| `Handle`, `HandleServerError`, `ResolveOptions` from `@sveltejs/kit/hooks`; `SubmitFunction`, `ActionResult` from `$app/forms` | 6 files | the types moved |
| `error(status, message, { kind })` | 5 files | the old form is deprecated |
| `pushState` and `replaceState` become `goto(…, { shallow: true })` | `Feed`, `History`, root layout | deprecated |
| `invalidateAll` becomes `refreshAll` | `theme.ts`, `enhance.svelte.ts`, root layout | deprecated; see R4 |
| `handleError` | `hooks.server.ts` | see R3 |
| Expected values in two tests | `enhance.test.ts`, `changes/[id]/page.server.test.ts` | results now carry `location`, error bodies carry `status` |

`API_URL` stays optional, with the same local default as today. `src/env.ts` must not demand a value, or a local start
without settings would break.

**Alternatives considered**: *run the whole tool and accept its output* (hundreds of changed lines that mean nothing);
*keep `$lib` through `kit.alias`* (that option is deprecated, FR-016).

## R3. What the server logs

**Decision**: `handleError` looks at `kind`, which SvelteKit 3 passes in:

- `app` (the app called `error()` itself): log nothing and return nothing. The page gets the body as it was passed.
- `framework` (for example an address without a page): log one line, as today.
- anything else: log one line with the error's name and message, as today.

**Rationale**: SvelteKit 2 did not call the hook for expected refusals. SvelteKit 3 does, and the current code would log
`Error: [object Object]` for each. The API module already logs the refused call by its path template, so nothing is
lost. The body of a "not in this account" refusal holds the user's email address, so it must not reach the log (FR-011).
Returning nothing keeps the refusal's own details, which choose the error page.

In the trial the log of the upgraded image showed no new error lines for refusals. An unknown address logged
`/nope Error: Not Found` (before: `Error: Not found: /nope`).

**Alternatives considered**: *log refusals at a lower level* (nobody asked for it, and it doubles the API line).

## R4. Behaviour that changes on its own

| Change in SvelteKit 3 | Effect here | Action |
|---|---|---|
| `preloadData` reports a failed load instead of only a loaded one | a press on a change whose history is gone now shows the error page; today nothing happens | keep, and test it |
| `refreshAll` keeps `page.state`; `invalidateAll` cleared it | the history card stays open when another tab changes the theme; today it closes | use `refreshAll` |
| Shallow navigation triggers `beforeNavigate` | the two "leave this page?" guards are on pages without shallow navigation | none |
| Enhanced forms go to another page if their action is there | every enhanced form posts to its own page | none |
| Links to the current page refresh its data | accepted in the spec | none |
| Checks for a new version every hour and when a tab gets focus | a small static request; the app shows nothing for it | keep the default |
| Redirects to other sites need permission | all redirects are internal and go through `safeNext` | none |
| Static files get no `Last-Modified` and are listed at build time | nothing adds files to the image afterwards | none |

## R5. Running it

**Decision**: no change to the Dockerfile, `deploy/compose.yaml`, `.env` or DEPLOY.md.

**Rationale**: the image was built from the unchanged Dockerfile steps with the old and the new code. Both started on
Node 24 with the settings the stack definition uses. Image size is the same (301 and 302 MB). Checked on the new image:

- `ORIGIN`, `ADDRESS_HEADER`, `XFF_DEPTH`, `PORT` and `HOST` work. The migration guide calls `ORIGIN` removed, but
  adapter-node 6.0.2 [supports it again](https://github.com/sveltejs/kit/pull/17632). Moving it to `paths.origin` would
  fix the address at build time, and one image serves every installation.
- A form from the app is accepted with `Origin: null`, and the same form from another site gets 403. So
  `csrf.trustedOrigins: ['*']` plus the check in `hooks.server.ts` keep working.
- The content security policy and the other security headers are present.
- A request without the proxy header gets 500 with the same explanation in the log as DEPLOY.md describes.

## R6. How to prove nothing broke

**Decision**:

1. Add one browser test file, `e2e/behaviour.spec.ts`, and a few extra answers to the stub API.
2. Let Playwright start `node build` instead of `vite preview`, with the settings of the stack definition.
3. Do both on the old version first, as a separate commit that passes CI. Then upgrade.
4. Add the two checks for the defects of today together with the upgrade.

**Rationale**: 18 trial tests ran against both images. The old one passed 16 and failed exactly the two of R4. The new one
passed all 18. `vite preview` does not use adapter-node, so today no check starts the server that is shipped (FR-008).
Starting `node build` closes that gap without a new job.

The stub picks its answers from the session token, as it does for the language: for example a token that starts with
`gone-` gets a 404 for a history, and `stepup-` must confirm its password first. Tests stay independent and can run in
parallel.

**Alternatives considered**: *test the Docker image in CI* (slower, and the only extra coverage is the Dockerfile, which
does not change; it is checked by hand in [quickstart.md](./quickstart.md)); *screenshots of every page* (011 found them
too dependent on the machine).
