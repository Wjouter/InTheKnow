# Data model: Mobile web notifications

Migration `008_web_push.sql`. Everything else of 003 stays as it is.

## `push_device` (new)

| Column | Type | Rules | Why it is stored (constitution II) |
|---|---|---|---|
| `channel_id` | bigint | primary key, refers to `channel`, `ON DELETE CASCADE` | the device is a channel |
| `session_id` | bigint, null | refers to `session`, `ON DELETE CASCADE`; indexed | to stop the device when its session is ended on purpose (FR-018). Null once the session lapsed through disuse |
| `endpoint` | text | not null, 1 to 2048 characters, `https://` | personal data and a secret: where to deliver |
| `endpoint_hash` | bytea | not null, unique, 32 bytes (SHA-256) | one account per device (FR-019); finding a device without comparing the secret |
| `p256dh` | bytea | not null, 65 bytes | the device's public key, to encrypt for it |
| `auth` | bytea | not null, 16 bytes | the device's secret, to encrypt for it |
| `name` | text | not null, 1 to 60 characters | to recognise the device, such as "Safari on iOS"; made like a session's name (004) |

At most one device per session: `UNIQUE (session_id)`.

**Trigger**: after a `push_device` row is deleted, its `channel` row is deleted, with its deliveries and messages.

## `channel` (003)

- `type = 'web-push'`; `target` is `endpoint_hash` in base64url. Never the address.
- `status`: starts `active`. `awaitingConfirmation` does not occur (FR-004).
- **Limit** (FR-003a): the trigger `channel_limit_check` counts rows of the same `type` instead of all rows. The error name
  stays `channel_limit`.

## States

| From | Event | To |
|---|---|---|
| none | turned on, on the device itself | `active`, and a `test` message is queued |
| `active` | paused / resumed, from any device of the account | `paused` / `active` |
| `active` | the delivery service says the device is gone | `failing`, reason `device_gone` |
| `failing` | turned on again on that device | replaced by a new `active` one |
| `failing` for 30 days | clean-up (FR-020) | deleted |
| any | removed; signed out; session ended; account-wide sign-out; turned on for, or used by, another account; account deleted | deleted |
| any | session lapsed through disuse | unchanged, `session_id` null |

Turning on again in the same session replaces that session's device, so it stays one entry in the list.

## In the browser only (local storage)

| Key | Meaning |
|---|---|
| `itk_app_hint` | the hint to set up the app was dismissed |
| `itk_push_hint` | the hint to turn on notifications was dismissed, or notifications have been on here once |

Not sent to the server (FR-028). Cleared with the browser's site data.
