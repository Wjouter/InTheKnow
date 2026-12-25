# Contract: Between server, browser and student

## Message to the device (encrypted, FR-021)

```json
{ "title": "Robotics: rooms changed", "body": "D1.05 → D2.12\nMinor robotics", "lang": "en", "path": "/changes/123" }
```

| Message | `title` | `body` | `path` |
|---|---|---|---|
| one change | event name, kind of change; "low priority" when it applies | old and new value, or date and time; calendar name | `/changes/{id}` |
| several changes | "{n} timetable changes" and the calendar, or the number of calendars, as the email's subject | event names, one per line, then "and {n} more" | `/changes` |
| test, and the first after turning on | "Notifications work" | "Timetable changes will appear here." | `/notifications` |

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
