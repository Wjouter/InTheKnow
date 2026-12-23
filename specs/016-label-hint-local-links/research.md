# Research: Label hint and local email links

## R1. Where the hint gets the calendar's own name

- **Cause**: the page uses `name` from `GET /api/me/calendars/{id}/notifications`. That is the name emails show: the
  label first, then the feed's name, then the host.
- **Decision**: the endpoint also returns `defaultName`: the feed's name, else the host. The hint uses it.
- **Rationale**: `name` keeps the meaning that [003's contract](../003-notification-channels/contracts/api.md) gives it
  here and in `GET /api/me/calendars`.
- **Alternatives considered**:
  - Leave the label out of `name` on this endpoint. That needs no frontend change, but `name` would then mean something
    else here than in the list of calendars.
  - Drop the name from the hint. The user then no longer sees what clearing the label gives.

## R2. How the links reach the API in the local container setup

- **Cause**: the setup sets `PublicBaseUrl` to the web interface (port 3000), which has no `/n/` pages. In production
  the operator's proxy sends `/n/` to the API. Locally there is no proxy, and the API's port is not published.
- **Decision**: publish the API on `127.0.0.1:5001` and set `PublicBaseUrl` to `http://localhost:5001`.
- **Rationale**: two lines of configuration, and the same arrangement as local development, where `PublicBaseUrl` is the
  API's own address too. Port 5000 stays free for `dotnet run`.
- **Consequence**: the API shares Mailpit's network, because plain SMTP is allowed to localhost only. The port is
  therefore published on the `mailpit` service, and is also reserved when only `db` and `mailpit` run. Nothing answers
  there then.
- **Alternatives considered**:
  - Add a proxy container, as in production. That is a new service for three pages (constitution, principle I).
  - Let the web interface forward `/n/`. That puts code for local use only in the app that ships.
