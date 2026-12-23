# Quickstart: checking the label hint and the local links

## Automated checks

The backend and frontend checks of [QUICKSTART.md](../../QUICKSTART.md#run-the-checks), and `npm run test:e2e` in
`frontend/`.

## By hand

Start the whole app: `docker compose --profile app up -d --build`. Make an account as in
[QUICKSTART.md](../../QUICKSTART.md#try-the-whole-app-in-containers).

| # | Do | Expect | Covers |
|---|---|---|---|
| 1 | Give a calendar a label and open its notifications page | The hint names the calendar's own name | US1-1, US1-3 |
| 2 | Clear the label and save | The calendar has the name from the hint | US1-4 |
| 3 | Add an email address. Open its email at http://localhost:8025 and follow the confirm link | The confirm page opens and the address becomes active | US2-2 |
| 4 | Send that address a test email, follow its unsubscribe link and press the button | The address no longer gets emails | US2-1 |
| 5 | Add another address and follow the decline link | The decline page opens and its button works | US2-2 |
| 6 | Follow the settings link in the test email | The web interface opens | US2-3 |
| 7 | `docker compose ps` | The API's port is bound to 127.0.0.1 | FR-004 |

Done on 2026-12-23: all seven steps gave the expected result, in Chromium and with the real API, database and Mailpit in
containers. The calendar was put in the database by hand, without a real feed. The images were put together from a local
build instead of the two Dockerfiles, which this change does not touch, because the test machine's network blocked
downloads during an image build.
