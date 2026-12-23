# Quickstart: checking the SvelteKit 3 upgrade

## Automated checks

From `frontend/`, once per machine `npx playwright install chromium`, then:

```bash
npm ci && npm audit
npm run check && npm test && npm run build
npm run test:e2e
```

Expected: `npm ci` needs no extra option, `npm audit` finds 0 vulnerabilities, `check` ends with 0 errors and 0
warnings, and all tests pass. The browser tests start the built server themselves with a stub API.

**Before the upgrade**, run `npm run test:e2e` on the commit that only adds the tests. It must pass there too (FR-007).

These searches must find nothing:

```bash
grep -rnE "from '\\\$(lib|env)|invalidateAll|pushState|replaceState" src
ls svelte.config.js
```

## By hand, with the real backend

The automated tests use a stub API, so do this once with the Docker images and the real API. Build both versions of the
web image from the repository root (`docker build -f frontend/Dockerfile -t <name> .`) and use the stack definition and
proxy of DEPLOY.md with an existing `.env`.

| # | Do | Expect | Covers |
|---|---|---|---|
| 1 | On the old version, sign in, choose Dutch and dark. Leave a page open. Switch to the new image | The stack is healthy; still signed in, Dutch and dark. The page left open works after a reload (see the note) | US1-8, US2-1, FR-002 |
| 2 | Sign out and in again, with a code if the account has 2FA | Works | US1 |
| 3 | Open a change, close the card, open another | As before | US1-1 |
| 4 | Change the password more than 10 minutes after signing in | The password is asked for, then the change completes | US1-4 |
| 5 | Remove a calendar | The calendars page says so, once | US1-5 |
| 6 | Turn JavaScript off, sign in, save the preferences | Works | US1-9 |
| 7 | Stop the API and open a page; start it again | The "unavailable" page, then a working one | US1-7 |
| 8 | Read the web log of steps 1 to 7 | Only the lines of [contracts/server.md](./contracts/server.md), without personal data | US2-3, US2-4 |
| 9 | Go back to the old image | Still signed in, everything works | US2-5 |

Note on step 1: pressing a change in a tab left open from the old version changes the address but shows no card, until a
reload. Its script asks for a file that the new image no longer has. Every release of the SvelteKit 2 version did this,
also without this upgrade. A page loaded from the new version opens the full history page instead.

After the merge, close Dependabot pull request 35 if GitHub did not do it (US3-4).
