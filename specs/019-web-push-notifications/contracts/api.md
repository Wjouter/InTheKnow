# Contract: API additions

Extends [003 contracts/api.md](../../003-notification-channels/contracts/api.md). Same rules: signed-in session, camelCase,
Problem Details with a `reason`. No response contains a delivery address, a key of a device, or a hash of either (FR-022).

## Changed

- **`Channel`**: for `"type": "web-push"`, `target` is the device's name and `accountAddress` is `false`. New field
  `current`: `true` for the device of the session that asks; always `false` for email.
- **`GET /api/me/channel-types`**: when configured, contains `{ "type": "web-push", "publicKey": "<base64url>" }`.
- **`GET /api/admin/channel-types`**: contains `web-push` with the same fields as `email`. No other change.
- **`POST /api/me/channels`** with `web-push`: `400 invalid_type`. A device is only turned on through the route below.
- **`POST …/{channelId}/confirmation`** for a device: `409 invalid_status`.
- `pause`, `resume`, `test`, `DELETE`: unchanged, also for devices.
- `channel_limit` counts per type (5 addresses, 5 devices).

## `POST /api/me/devices`

Turns on notifications for the device of this session.

```json
{ "endpoint": "https://…", "p256dh": "<base64url, 65 bytes>", "auth": "<base64url, 16 bytes>" }
```

`201` returns the `Channel`, `active` and `current`. A first notification is queued. The device that this session had, and
any entry this account has for this address, is reused as the same entry; on another account it is removed. The name comes from the `User-Agent` header.

| Status | `reason` |
|---|---|
| `400` | `invalid_device` (malformed, or a key that is not a point on the curve), `unknown_push_service` (host not listed, research R5) |
| `409` | `channel_limit` |
| `503` | `type_unavailable` |

## `POST /api/me/devices/link`

Same body. Called by a browser that already has a subscription (research R4). Never creates a device.

`200` returns `{ "linked": true }` when this account has the device, now tied to this session, and `{ "linked": false }`
otherwise. Same `400` and `503`.

## Configuration

| Key | `.env` | Default | Rule |
|---|---|---|---|
| `InTheKnow:Notifications:WebPush:PrivateKey` | `PUSH_PRIVATE_KEY` | empty | base64url, 32 bytes, a valid P-256 key; `PublicBaseUrl` is then required. Anything else stops the start with a message that does not contain the value |

Command: `docker compose run --rm api make-push-key` prints one new key and changes nothing.
