# Contract: Between server, browser and student

## Message to the device (encrypted, FR-021)

```json
{ "title": "Rooms changed: Robotics", "body": "D1.05 → D2.12\nTue 5 Jan 09:00–10:30\nMinor robotics", "lang": "en", "path": "/changes/123" }
```

**One change**: the title says what happened first, then to which event, because a phone cuts a long title at its end. The body
starts with what a collapsed notification must show. `path` is `/changes/{id}`.

| Change | `title` | `body`, a line each |
|---|---|---|
| a field | `Rooms changed: Robotics` | `D1.05 → D2.12`; `Tue 5 Jan 09:00–10:30`; calendar |
| time | `Time changed: Robotics` | `Tue 5 Jan 09:00–10:30 → 11:00–12:30`, or both days when it moves to another; calendar |
| added, removed | `Removed: Robotics` | `Tue 5 Jan 09:00–10:30`; rooms or location; calendar |

A low-priority change has " · low priority" after the calendar.

**Several changes**: `title` is the number of changes and the calendar, or the number of calendars, as the email's subject;
`path` is `/changes`. The body has a line per change, at most 10, then "and {n} more changes". The soonest event comes first,
low-priority changes last.

| Change | Line |
|---|---|
| rooms or location | `Robotics: D1.05 → D2.12` |
| time | `Robotics: Tue 5 Jan 09:00–10:30 → 11:00–12:30` |
| any other field | `Robotics: teachers J. Jansen → P. de Vries` |
| added, removed | `Robotics: added, Tue 5 Jan 09:00–10:30` |
| the same line three times | `Robotics: D1.05 → D2.12 (3×)` |

**Test**, and the first after turning on: "Notifications work", "Timetable changes will appear here.", `/notifications`.

Texts are cut as in research R8. Headers: `Content-Encoding: aes128gcm`, `TTL`, `Urgency: high`, `Authorization: vapid …`.

## `push-worker.js`

- On a message: always shows a notification (FR-010), also when the message cannot be read (then: "InTheKnow", path `/`).
- On a tap: closes it, focuses an open InTheKnow window and goes to `path` there, or opens a new window. A `path` that does
  not start with a single `/` becomes `/`.
- Signed out: the existing gate sends the student to sign in and back to `path`.

## Notifications page (`/notifications`)

Two sections: **This device and other devices** first, **Email addresses** below, each with its own texts and limit.

| State of this device | Shown |
|---|---|
| type not configured | "Notifications on devices aren't available." No button, no steps |
| can, and off | button "Turn on notifications on this device"; on Android in a browser also a link to the app guide |
| iPhone or iPad in a browser | the Home Screen steps |
| known not to be able to | short text with the reason (research R11) |
| permission refused | how to allow it again, for this kind of device |
| on | the device in the list, marked "This device"; with an active email address also: changes keep coming by email, pause it below |
| turning on failed | the reason, and the button again |

Actions per status for a device: `active`: pause, test, remove. `paused`: resume, remove. `failing`: remove, and on the device
itself the button to turn on again.

Permission is asked only in the tap on the button, before anything else is awaited, because an iPhone requires that.

## App guide (`/settings/app`)

A fifth settings tab, "App". The steps for this device first, then the other kinds, folded. Contents: research R12.

## Hints

One line with a link and a dismiss button, in the page flow above the content (not over it), on `/`, `/changes` and
`/calendars`. At most one at a time: set up the app (FR-027) or, in the app, turn on notifications (FR-032).
Dismissing shows "You can find this later in Settings, App".
