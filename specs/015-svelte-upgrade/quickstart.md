# Quickstart: checking the Svelte upgrade

## Automated checks

From `frontend/`, once per machine `npx playwright install chromium`, then:

```bash
npm ci && npm audit
npm run check && npm test && npm run build
npm run test:e2e
```

Expected: 0 vulnerabilities, 0 errors, 0 warnings, and all tests pass. On the commit that only adds the tests,
`npm run test:e2e` passes too (FR-003).

These searches must find nothing:

```bash
grep -rnE "\buse:|\bclass:|\{@const" src --include=*.svelte
grep -rl "url(data:font" build/client
```

## Once, before the release

| # | Do | Expect | Covers |
|---|---|---|---|
| 1 | Take a screenshot of every page of `contrast.spec.ts` in both versions, light and dark, phone and desktop | No difference | US1-6 |
| 2 | Start the new web image with the real API and the settings of `deploy/compose.yaml`. Sign up or sign in, save the preferences, save a filter rule | Works; the log has no error lines | US1, SC-004 |
| 3 | Go back to the old image | Still signed in | SC-004 |

Done on 2026-12-23: 148 screenshots (37 pages, two themes, two widths) were identical. With the real API in Docker, an
account that signed in on the old image stayed signed in on the new one and after going back. Saving preferences, and
creating, changing and deleting a preset worked, without errors in the browser console or the web log. A calendar's own
filter was only tested against the stub API.
