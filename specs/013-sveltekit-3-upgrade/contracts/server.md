# Contract: the web server

What the operator and the proxy rely on. All of it is the same before and after the upgrade.

## Settings

| Variable | Meaning |
|---|---|
| `ORIGIN` | the public address, from `PUBLIC_URL` |
| `API_URL` | the API's internal address; without it `http://localhost:5000` |
| `ADDRESS_HEADER`, `XFF_DEPTH` | where the visitor's address comes from |
| `HOST`, `PORT` | where the server listens |

`node build` starts the server. SIGTERM stops it.

## Requests

- `POST`, `PUT`, `PATCH` and `DELETE` are accepted when `Sec-Fetch-Site` is `same-origin`, or, without that header, when
  `Origin` equals `ORIGIN`. Anything else gets 403.
- Every page and form response from the app has `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`,
  `X-Content-Type-Options: nosniff` and `Cache-Control: no-store`. Pages also have the content security policy.

## Log lines

| Event | Line |
|---|---|
| Every request | `<time> <method> <path> <status> <duration>ms` |
| The API refuses or cannot be reached | `api <method> <path template> <status> <reason>` |
| A refusal the app chose (`error()`) | no line of its own |
| An address without a page | `<time> <path> Error: Not Found` |
| An unexpected error | `<time> <path> <name>: <message>` |

No line holds a query string, token, email address, account or IP address (005 FR-047).
