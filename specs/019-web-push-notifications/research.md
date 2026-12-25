# Research: Mobile web notifications and InTheKnow as an app

Facts were checked on 2026-12-25. "Tried" means it was run against this repository's code or stack that day.

## R1. Sending: the platform's own cryptography, no library (FR-021)

**Decision**: `WebPushChannel` encrypts and signs with the .NET base class library: `ECDiffieHellman`, `HKDF` and `AesGcm`
for the content (RFC 8291, `aes128gcm`) and `ECDsa` for the sender's signature (VAPID, RFC 8292). About 60 lines.

**Rationale**: the constitution prefers the standard library to a new dependency, and asks for platform features instead of
hand-rolled cryptography. No primitive is written here; the code only puts the standard's fields in order. Tried: the
worked example in RFC 8291, appendix A, comes out byte for byte the same. That example becomes a test. An invalid key from
a browser is refused by the platform.

**Alternatives considered**: `Lib.Net.Http.WebPush` 3.3.1 (MIT, last release March 2025) is sound, but adds two packages
for the same calls. `WebPush` 1.0.13 brings a complete second cryptography library (Portable.BouncyCastle).

## R2. A device is a channel plus one row of its own (FR-003, FR-022, FR-024)

**Decision**: a `channel` row of type `web-push`, and a `push_device` row with the delivery address, its keys and the
session. `channel.target` holds a hash of the delivery address, never the address. `WebPushChannel` reads the row by that
hash when it sends. The API returns the device's name where an email channel returns its address.

**Rationale**: the seam of 003 (`IChannelType`, the notifier, statuses, retries, deliveries) stays as it is. The address is
a secret and can be longer than the 254 characters of `target`. With a hash in `target`, no existing query, log line or
response can leak it.

**Alternatives considered**: address and keys as JSON in `target`: every place that shows or logs a target becomes a leak.
A separate table without `channel`: repeats 003.

## R3. Turning off with the session (FR-017 to FR-019)

**Decision**: `push_device.session_id` refers to `session` with `ON DELETE CASCADE`, and a trigger removes the `channel` row
when its `push_device` row goes. So every deliberate end of a session removes its device, in the same transaction, whichever
code ends it. The clean-up of unused sessions first sets `session_id` to null, so those devices stay.

Account-wide actions also remove devices without a session. The six places that delete all sessions of an account
(`AccountApi`: sign out everywhere; `Accounts`: reset, changed password, two-step off, two-step off by an admin, disable)
go through one helper that also deletes those devices.

**Rationale**: forgetting a place would leave a lost phone receiving notifications. With the cascade, forgetting is not
possible for a single session. Tried in PostgreSQL 18: the clean-up keeps the device, a deleted session removes it with its channel, and
removing a channel or an account works as well.

**On the device**: signing out also cancels the browser's own subscription before the form is sent. It is a second lock for
a message that is already on its way; the server does not depend on it.

## R4. Which device is this? (FR-015, FR-019, edge cases)

**Decision**: the API marks the channel whose session is the request's session as `current`. Once per page load, a
signed-in browser that has a subscription calls `link` with it. The server then:

1. finds the address on this account: ties it to the current session;
2. finds it on another account: removes it there;
3. does not find it, but this session has a device: the browser changed its address, so it is updated in place;
4. finds neither: does nothing. A device that was removed elsewhere is therefore never turned on again by itself.

**Rationale**: nothing about the address has to be sent to the browser or kept there. One extra request per page load, only
in browsers with notifications on. The event browsers offer for a changed address is not used, because the user may be
signed out when it fires.

## R5. Where the server may send to (FR-023)

**Decision**: an address must be `https`, on the default port, without user information, at most 2048 characters, and on one
of the known delivery services:

| Service | Host |
|---|---|
| Google (Chrome, Samsung Internet, Edge on Android, Opera) | `fcm.googleapis.com` |
| Apple (iPhone, iPad, Safari on macOS) | `*.push.apple.com` |
| Mozilla (Firefox) | `*.push.services.mozilla.com` |
| Microsoft (Edge on Windows) | `*.notify.windows.com` |

The connection also uses the guard of 001's `Fetcher`, which refuses private addresses at the moment of connecting, and
follows no redirects. That guard moves to a shared helper.

**Rationale**: anybody with an account can submit an address. A list keeps the server from being used to send requests to
arbitrary sites, which a check on private addresses alone would allow. Apple names `*.push.apple.com` in its documentation;
the others are the services' current hosts and are checked again when the list is written.

**Consequence**: a browser with another service is refused with a clear reason (FR-033) until its host is added.

## R6. Answers of a delivery service (FR-020, edge cases)

| Answer | Result (003) | Reason code |
|---|---|---|
| 2xx | `Sent` | |
| 404, 410 | `TargetRejected`: failing, deleted after 30 days | `device_gone` |
| 429 | `TargetFailed`: later again | `push_429` |
| any other status | `TargetFailed` | `push_{status}` |
| no connection, timeout (10 s) | `TargetFailed` | `push_unreachable` |

**Decision**: never `TypeUnavailable`, because that would also stop the devices of the other services. After no connection or
a 5xx, the channel skips that host for one minute and answers `push_unreachable` at once, so that one slow service does not
hold up the single sender loop of 003.

**Lifetime and urgency**: `TTL` is what is left of the retry window, counted from the oldest change in the message, so a phone that was off does not get old news, and
`Urgency: high`, because it is a visible message that is wanted now.

## R7. Rate (003 FR-016)

**Decision**: no limit for this type (`MaxMessagesPerMinute = int.MaxValue`).

**Rationale**: the limit exists for mail servers. In the notifier a real limit also means at most one message per pass of
one second, so 1,000 devices would take 17 minutes, over the 10 minutes of SC-001. Without spacing, a pass sends up to 100
messages.

## R8. The text of a notification (FR-006 to FR-008)

**Decision**: the server makes the finished text (title, body, language, path) from the same `Message`, `Texts` and format
functions as the email. The limit is 4 KB encrypted (Apple's documentation), which leaves 3,993 bytes. The title
is cut to 100 characters, one change to about 300, and several changes to 10 lines of 90, at a word, with an ellipsis: together
below the limit whatever the characters are.

A line says what changed, not only which event, because a phone shows more of the text after a long press (Wouter,
2026-12-25). Apple and Google do not document how many lines they show, so that is looked at on real phones
([quickstart.md](./quickstart.md) step 6).

**Form**: follows Apple's
[guideline](https://developer.apple.com/design/human-interface-guidelines/notifications) (short title, readable at a glance, no
app name, no full stop) and Android's
[guide](https://developer.android.com/design/ui/mobile/guides/home-screen/notifications) (title of about 30 characters that stays
on one line, most important first; about 40 characters of text before expanding; nothing said twice). So the kind of change comes
before the event's name, the first line of text is the change itself, and dates have no year. Both let the phone cut a text; the
app only cuts for the size limit above.

**Rationale**: the browser then needs no translations, dates or time zones, and email and notification cannot differ.

**Alternatives considered**: Apple's "declarative" notifications, which need no script in the browser. They only work in
newer Safari, so the script is needed anyway; two paths means more to test on real phones.

## R9. The script in the browser

**Decision**: one small file, `static/push-worker.js`, in plain JavaScript: show the notification, and open its path on a tap.
It handles no page requests. It is registered from the Notifications page, not for every visitor.

**Rationale**: SvelteKit's own service worker support bundles only for production and registers for everybody. A static
file works the same in development and production. Tried with the built server: the existing content security policy allows
it, and the server serves the file and `manifest.webmanifest` to visitors who are not signed in. Tried in Chromium: a push
message shows the notification with title, text, language and path.

**Safety**: the worker opens only paths of this site; anything else opens the home page.

## R10. InTheKnow as an app (FR-005, FR-027 to FR-032)

**Decision**: `static/manifest.webmanifest` with a fixed `id`, `display: standalone`, `start_url: /`, and the icon of 018 in
192 and 512 pixels, plus one "maskable" version for Android's round icons. No offline support, so nothing that suggests it.

The browser decides on the hints, after the page has loaded, because the server cannot know whether a page is open from the
Home Screen. Dismissals are kept in the browser's local storage. The guide is a new settings tab, `/settings/app`.

Chrome and Samsung Internet may announce that a site can be installed (`beforeinstallprompt`). The app keeps that event for
the guide's button, which also stops the browser's own banner (FR-030). If it never comes, the guide shows the steps by hand.

## R11. Supported, not supported, or not sure (FR-011, FR-033)

**Decision**: one pure function takes what the browser says about itself and gives one answer for the app and one for
notifications. It is tested with a table of real browser descriptions.

| Case | App | Notifications |
|---|---|---|
| Opened from the Home Screen | already set up | ask the browser |
| iPhone or iPad, in a browser, 16.4 or later or unknown | yes | first the Home Screen |
| iPhone or iPad, version known to be below 16.4 | no: "needs iOS 16.4 or later" | no, same reason |
| Android, browser has the functions | yes | yes |
| Android, browser lacks them | not sure, so yes | no: "this browser cannot do it" |
| The built-in browser of another app | no: "open in your browser" | no, same reason |
| Computer | no hint | ask the browser |
| Anything else on a phone | not sure, so yes | ask the browser |

An iPad describes itself as a Mac; it is recognised by its touch screen. Asking the browser means: do the functions exist,
and is permission not refused. That is certain, so "not sure" remains only for setting up the app.

## R12. The steps in the guide (FR-012, FR-012a, FR-013)

- **iPhone and iPad**: Apple's
  [user guide](https://support.apple.com/guide/iphone/open-as-web-app-iphea86e5236/ios): open the menu or tap Share, choose
  "Add to Home Screen" (under "Edit Actions" when missing), keep "Open as Web App" on, tap "Add". Since iOS 26 that switch is
  on by default.
- **Chrome on Android**: menu, then "Install app" or "Add to Home screen". **Samsung Internet**: menu, then the entry to add
  the page to the Home screen. Sources disagree on the exact words, which also differ per version, so both are read from a
  real phone before the release (tasks), and the steps name the symbol first.

## R13. The operator's key (FR-025)

**Decision**: one secret, `InTheKnow:Notifications:WebPush:PrivateKey` (`PUSH_PRIVATE_KEY` in `.env`), 32 bytes as base64url.
The public key follows from it (tried). A server command `make-push-key` prints a new one, next to the existing
`make-admin`. Empty means: not available. The contact address that the services ask for is `PublicBaseUrl`.

**Changing the key** makes every device's subscription useless. A browser that notices a different public key offers to turn
notifications on again. The deployment guide says to keep the key.

## R14. Testing without a phone

- Backend: a fake delivery service behind `HttpMessageHandler`, which decrypts what it gets; 003's delivery tests also run
  over this type (SC-004).
- Frontend: Playwright, with a stand-in for the browser's subscribe call, since a real one needs Google's servers. A message is
  delivered to the real worker through the browser's developer tools. This needs the full Chromium (`channel: 'chromium'`);
  the small headless one always refuses notifications (tried).
- By hand on a real iPhone and a real Android phone: everything in [quickstart.md](./quickstart.md) § Real phones. Nothing
  above replaces this.
