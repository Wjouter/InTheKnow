# Feature Specification: Mobile web notifications and InTheKnow as an app

**Feature Branch**: `claude/project-thread-m4jd8c`

**Created**: 2026-12-25

**Status**: Approved

**Input**: [Issue 46](https://github.com/Wjouter/InTheKnow/issues/46), "Mobile web notifications": "Add 'app like' notifications
to the app: https://developer.apple.com/documentation/usernotifications/sending-web-push-notifications-in-web-apps-and-browsers.
And instructions on how to activate them in the app."

**Builds on**: [003-notification-channels](../003-notification-channels/spec.md), which was made so that web push could be
added as a second channel type (003 US6), [004-accounts-login](../004-accounts-login/spec.md) (sessions) and
[005-sveltekit-frontend](../005-sveltekit-frontend/spec.md) (the Notifications page; it left web push and the Home Screen
out of scope).

## Clarifications

### Session 2026-12-25

- Q: Do devices count toward the limit of 5 channels, together with email addresses? → A: No. Email addresses and devices
  each have their own limit.
- Q: Does a device come on top of email, does signing out stop it (but disuse not), are computers included, and may
  lesson names show on the lock screen? → A: Yes to all.
- Q: Should InTheKnow present itself as an app that can be put on the Home Screen? → A: Yes. On a phone that supports it,
  the app hints that it can be set up as an app and guides the user through it (User Story 5).
- Q: Must Android users also set up the app before they can turn on notifications? → A: No. It is recommended to everyone
  and needed only on iPhone and iPad, where Apple requires it.
- Q: What if a device may not support something? → A: Known not to: no hint, and a short text with the reason in the
  place of the setting. Not sure: treat it as supported (FR-033).
- Q: What does a notification about several changes show? → A: What changed, on a line per change, so that a long press
  shows it without opening the app; not only the names of the events (FR-006).
- Q: Which devices come first? → A: Android and iPhone/iPad have the same, highest priority. Computers come after them
  (User Story 6).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Get a notification on my phone when a lesson changes (Priority: P1)

A student opens InTheKnow on their phone, goes to the Notifications page and taps "Turn on notifications on this device".
The phone asks for permission, they allow it, and a first notification shows that it works. From then on a lesson change
shows up on the lock screen like that of any other app. Tapping it opens the change in InTheKnow.

**Why this priority**: this is the request. A student sees a room change in the corridor, without opening their mail.

**Independent Test**: on an Android phone, turn notifications on, close the browser, record a change on one of the
account's calendars, and check that the notification appears and opens the right change when tapped.

**Acceptance Scenarios**:

1. **Given** a signed-in student on a device that supports notifications, **When** they tap the button and allow
   notifications, **Then** the device is listed as active and gets a first notification that says it works.
2. **Given** an active device and a closed app, **When** a change that the student's filter does not hide becomes due,
   **Then** the device shows a notification with the event's name, what changed and which calendar it is from.
3. **Given** several changes in one collection window (003 FR-014), **When** the window ends, **Then** the device shows
   one notification that says how many changes there are and shows what changed for each of the first ones, on a line
   of its own; expanding it (such as a long press on an iPhone) shows them without opening the app.
4. **Given** a notification about one change, **When** it is tapped, **Then** that change opens. **Given** one about
   several changes, **Then** the list of changes opens.
5. **Given** a student who is signed out when they tap a notification, **When** they sign in, **Then** they land on the
   change it was about.
6. **Given** a change that is hidden by the filter, or is from a calendar with notifications off, **When** it is
   recorded, **Then** no device shows it, the same as for email.
7. **Given** a student with an active email address and an active device, **When** a change is due, **Then** both get it.
8. **Given** any page, **When** it is opened, **Then** the browser does not ask for permission until the student taps the
   button.

---

### User Story 2 - Be told how to turn it on (Priority: P1)

A student opens the Notifications page and sees the steps for the phone in their hand, on Android as well as on an iPhone
or iPad:

- **Android**: tap "Turn on notifications on this device" and allow them. That works right away in the browser. The page
  recommends setting up InTheKnow as an app as well (User Story 5), and says what to do when Android itself blocks the
  browser's or the app's notifications.
- **iPhone and iPad**: these only allow web notifications for a site that is on the Home Screen, so the page shows short
  steps instead of a button that cannot work: open the share menu, choose "Add to Home Screen", open InTheKnow from the
  new icon, sign in if asked, and tap "Turn on notifications on this device" there.

**Why this priority**: the issue asks for it. On an iPhone, User Story 1 does not work without these steps. On Android,
a phone that blocks notifications gives no sign of it, so the student needs to be told.

**Independent Test**: hand an iPhone and an Android phone that have never opened InTheKnow to somebody who does not know
the feature, open the Notifications page, and see whether they get a notification on both without help.

**Acceptance Scenarios**:

1. **Given** an iPhone or iPad with the page open in a browser, **When** the student opens the Notifications page,
   **Then** they see the Home Screen steps, and no button to turn notifications on.
2. **Given** InTheKnow opened from the Home Screen icon, **When** the student opens the Notifications page, **Then** they
   see the button and not the Home Screen steps.
3. **Given** InTheKnow opened from the Home Screen icon, **Then** it opens as an app of its own: its own window with the
   name InTheKnow and its icon (spec 018), without the browser's address bar.
4. **Given** an Android phone or tablet with a browser that supports notifications, **When** the page is opened, in the
   browser or from the Home Screen, **Then** it shows the button straight away, and in the browser also the
   recommendation to set up the app.
5. **Given** a student who refused permission earlier, **When** they open the page on that device, **Then** it says that
   the device blocks notifications and how to allow them again, because the app cannot ask a second time.
6. **Given** a browser that cannot do this (too old, or the built-in browser of another app), **When** the page is
   opened, **Then** it says so and what does work: a newer version, or opening the page in the phone's own browser.
7. **Given** any device, **When** the page is opened, **Then** the student can also open the steps for the other kinds of
   device, for example to read the iPhone steps on a laptop.
8. **Given** the language of the app, **Then** the steps are in that language, English or Dutch.

---

### User Story 3 - Manage my devices (Priority: P2)

The Notifications page lists the student's devices next to their email addresses. They recognise each one, see which is
the one in their hand, send a test, pause it, or remove it, from any device they are signed in on.

**Why this priority**: without it a student can still stop notifications in the phone's own settings, but cannot see what
is on, or stop a phone they no longer have.

**Independent Test**: turn notifications on on two devices, and from the first one test, pause, resume and remove the
second, checking after each step what the second receives.

**Acceptance Scenarios**:

1. **Given** two active devices, **When** the page is opened on one of them, **Then** both are listed with a
   recognisable name (such as "Safari on iPhone"), status and time of the last notification, and the current one is
   marked "This device".
2. **Given** an active device, **When** the student sends a test, pauses, resumes or removes it, **Then** it behaves as
   it does for an email address (003 US2, US7), and the texts speak of a device, not of an address.
3. **Given** the current device was removed, **When** the page is opened on it, **Then** it offers to turn notifications
   on again, without the phone asking for permission a second time.
4. **Given** a student who turned notifications on on a device, **When** they do not want the same changes by email any
   more, **Then** the page tells them emails still come and that they can pause them there.
5. **Given** 5 devices already, **When** another device is turned on, **Then** it is refused, and the page says to remove
   a device first. **Given** 5 devices and 1 email address, **When** an address is added, **Then** it is accepted.

---

### User Story 4 - Notifications stop when they should (Priority: P2)

A student signs out on a shared tablet, loses a phone, or deletes the app from the Home Screen. Their lesson changes do
not keep appearing on a device that is no longer theirs, and the Notifications page does not claim that a device works
when it does not.

**Why this priority**: a notification shows personal information on a locked screen, so it must not outlive the person's
use of the device. It matters once devices are in use.

**Independent Test**: for each way to end a session (FR-018), do it, record a change, and check that the device shows
nothing. Then remove the app from a phone, record a change, and check the device's status.

**Acceptance Scenarios**:

1. **Given** an active device, **When** the student signs out on it, **Then** that device is removed and gets no more
   notifications.
2. **Given** an active phone, **When** the student ends that phone's session from another device, **Then** the phone is
   removed. **When** they choose "sign out everywhere", or change or reset their password, **Then** all their devices are
   removed, except the one they make the change on if it stays signed in.
3. **Given** an active phone whose session ended only because it was not used for 30 days (004 FR-013), **When** a change
   is due, **Then** the phone still gets it; reading notifications without opening the app is normal use.
4. **Given** a student who removed the app or withdrew permission, **When** the next notification cannot be delivered for
   that reason, **Then** the device shows as "Not delivered" with the reason, and nothing more is sent to it.
5. **Given** a device that belongs to account A, **When** account B signs in to InTheKnow on it, **Then** A's
   notifications stop there, whether or not B turns them on.

---

### User Story 5 - Set up InTheKnow as an app (Priority: P1)

A student uses InTheKnow in their phone's browser. A small hint tells them they can put it on their Home Screen and use
it like a real app. They tap it and a guide takes them through it, step by step, for the phone and browser they are
using. From then on they open InTheKnow from its own icon, in its own window. The first time they do, the app points them
to turning on notifications, so on an iPhone one path leads from the browser to the first notification.

**Why this priority**: an app on the Home Screen is useful by itself, and on an iPhone it is the only way to get
notifications (User Story 2). A student who never opens the Notifications page would otherwise not find out.

**Independent Test**: open InTheKnow signed in on an iPhone and on an Android phone, follow the hint to the end, and
check that the app opens from its icon in its own window. This works without any notification being sent.

**Acceptance Scenarios**:

1. **Given** a signed-in student on a phone or tablet, in a browser that can add InTheKnow to the Home Screen, **When**
   they open one of the main pages (home, calendars, changes), **Then** a hint says that InTheKnow can be used as an app,
   with a way to the guide and a way to dismiss it.
2. **Given** the hint, **When** the student opens the guide, **Then** it shows the steps for their device and browser, in
   order, with the names and symbols of the buttons as they appear on that device.
3. **Given** a browser that lets a site start adding itself (such as Chrome on Android), **When** the student opens the
   guide, **Then** it offers one button that does it, with the steps by hand as a fallback.
4. **Given** the hint was dismissed, **When** the student comes back on that device, **Then** it does not appear again.
   Dismissing it says where the guide is, and the guide stays in the settings, on every device, to look up later.
5. **Given** InTheKnow opened from the Home Screen, **When** any page is shown, **Then** the hint to set it up as an app
   does not appear.
6. **Given** InTheKnow opened from the Home Screen for the first time, signed in, on a device without notifications,
   **When** a main page is shown, **Then** a hint offers to turn on notifications and leads to the Notifications page. It
   can be dismissed for good as well.
7. **Given** a computer, a phone that is known not to support this, or a visitor who is not signed in, **When** a page
   is opened, **Then** there is no hint.
8. **Given** a phone of which the app cannot tell whether it supports this, **When** a main page is opened, **Then** the
   hint is shown.

---

### User Story 6 - Notifications on a computer (Priority: P3)

A student who works on a laptop turns on notifications in the browser there, with the same button on the same page.

**Why this priority**: phones come first. A computer uses the same notifications, so it is supported, but nothing for
phones waits for it and no hints or app guide are made for it.

**Independent Test**: turn on notifications in a browser on a computer, record a change, and check that it appears there
and opens the change when clicked.

**Acceptance Scenarios**:

1. **Given** a computer with a browser that supports notifications, **When** the student turns them on, **Then** it is
   listed as a device and gets the same changes as their phone.
2. **Given** a computer, **When** any other page is opened, **Then** no hint about notifications or the app is shown.

---

### Edge Cases

- **Phone off or without a connection**: the notification arrives when it is back, if that is within the retry window
  (003 FR-026, default 24 hours). An older one is dropped.
- **A long event name or many changes**: the text is cut so that it stays within what every phone accepts (FR-008);
  tapping still shows everything.
- **Odd characters or markup in an event name**: shown as plain text.
- **Permission prompt closed without an answer**: nothing changes and the button stays.
- **Permission given, but registering fails** (no connection, or the limit of 5 devices): the page says so, the device is
  not listed as active, and the student can try again.
- **Already on the Home Screen, but opened in the browser**: an iPhone does not tell the browser this, so the hint can
  appear there. The student dismisses it once.
- **Removed from the Home Screen later**: the browser may show the hint again if it was never dismissed; nothing else
  changes there.
- **A page opened inside another app** (such as a mail app's own browser): the guide says to open InTheKnow in the
  phone's browser first, and there is no hint.
- **A tablet that presents itself as a computer** (as an iPad does): it gets the hint and steps of a tablet.
- **The same device turned on twice**: it stays one device in the list.
- **InTheKnow in the browser and from the Home Screen on one phone, or two browsers on one computer**: these are separate
  devices. Each has its own permission, sign-in and place in the list.
- **The browser gives the device a new delivery address by itself**: the next time the app is opened on it, the device
  keeps working under the same entry, without a new question.
- **The change was deleted, or its calendar removed, before the notification is tapped**: the app shows its usual "not
  found" page.
- **Tapping a notification while signed in to another account**: the app shows its usual "not found" page for a change
  of somebody else and reveals nothing.
- **Account disabled or deleted**: its devices get nothing more; with deletion they are deleted too.
- **The operator has not set this up**: the page says that notifications on devices are not available, and shows no
  button or steps. Email is not affected.
- **The delivery service of one browser maker is down**: only its devices wait and are retried. No device is marked as
  not delivered because of it.

## Requirements *(mandatory)*

### Functional Requirements

**Turning on**

- **FR-001**: A signed-in student MUST be able to turn on notifications for the device they are using, from the
  Notifications page, on every device and browser that supports web notifications.
- **FR-001a**: Android phones and tablets and iPhones and iPads MUST have the same priority: every requirement for phones
  holds for both, and the feature MUST NOT be released while it works on only one of them. The one difference is the Home
  Screen step that Apple requires. Computers have a lower priority: a problem that occurs only there MUST NOT hold up a
  release.
- **FR-002**: The app MUST NOT ask for the browser's permission by itself; only a tap on the button may do that.
- **FR-003**: A device MUST be a notification channel as spec 003 defines it, of a new type next to email. Which changes
  are sent, combining, time zone, language, retries and delivery status MUST work as they do for email (003 FR-003).
- **FR-003a**: An account MUST be able to have up to 5 devices and, separately, up to 5 email addresses; neither counts
  toward the limit of the other. This replaces the single limit of 5 channels in 003 FR-001.
- **FR-004**: A device MUST become active as soon as the student allows notifications on it. It needs no separate
  confirmation, because the permission and the sign-in on that same device already prove consent. One first notification
  MUST be sent to show that it works. It counts as a test notification (003 FR-023); when that limit is reached the
  device is turned on without it.
- **FR-005**: InTheKnow MUST be installable on the Home Screen with its own name and icon, and MUST open from there in
  its own window. Every page and flow, signing in and links in emails included, MUST remain usable, both from the Home
  Screen and in the browser. In its own window there is no browser back button, so every page MUST offer a way back or on.

**What a notification shows**

- **FR-006**: A notification about one change MUST show the event's name, what changed (old and new value for a changed
  field; date and time for an added, removed or moved event) and the calendar's name (003 FR-019a). Several changes in
  one message MUST give one notification with their number and a line for each of the first ones that fit: the event's name
  and what changed (old and new value; for an added or removed event, that and its date and time). Changes that would give
  the same line MUST share it, with their number. The rest are counted at the end ("and 12 more changes"). How many
  lines a phone shows, before and after expanding, is up to the phone.
- **FR-007**: A notification MUST be in the account's language and time zone (003 FR-017, FR-018a). It MUST mark a single
  low-priority change as low priority.
- **FR-008**: A notification MUST be cut to the size that all supported phones accept, at a readable point. The event's
  name and the kind of change MUST always be recognisable. It MUST NOT contain calendar links, tokens or data of others.
- **FR-009**: Tapping a notification MUST open the change it is about, or the list of changes when there are several, in
  InTheKnow; after signing in first when needed. Opening it changes nothing in the account.
- **FR-010**: Every message delivered to a device MUST show a visible notification. A phone may withdraw the permission
  of an app that delivers silent ones.

**Instructions**

- **FR-011**: The Notifications page MUST show what applies to the device in use: the button; the Home Screen steps
  (iPhone and iPad in a browser); how to allow notifications again (refused earlier); or that this browser cannot do it
  and what can.
- **FR-012**: The page MUST also offer the steps for iPhone and iPad, Android, and computers, whichever device is used.
- **FR-012a**: The Android steps MUST be right for Chrome and Samsung Internet, the two most used Android browsers in
  the Netherlands (StatCounter, June 2026), and MUST cover setting up the app, turning on notifications, and allowing
  them again when the browser or Android itself blocks them.
- **FR-013**: The iPhone and iPad steps MUST name the oldest version that works (16.4) and say that signing in again may
  be needed when the app is opened from the Home Screen.
- **FR-014**: All new text MUST be available in English and Dutch, and the steps MUST be readable without pictures and at
  320 pixels wide.

**InTheKnow as an app**

- **FR-027**: The app MUST show a hint that it can be set up as an app when all of these hold: the visitor is signed in;
  the device is a phone or tablet; its browser is not known to be unable to add InTheKnow to the Home Screen (FR-033);
  it was not opened from there; the hint was not dismissed on this device; and the page is home, calendars or changes.
  Nowhere else may the hint appear.
- **FR-028**: The hint MUST NOT cover content or block anything, and MUST be small enough that the page's own content
  stays visible on a 320 pixels wide phone. Dismissing it MUST be permanent for that device and remembered only there.
- **FR-029**: The guide MUST have its own address and its own permanent entry in the settings, there on every device and
  whether or not a hint was shown or dismissed. It MUST also be linked from the hint and the Notifications page.
  Dismissing the hint MUST tell the student that the guide is in the settings. The guide MUST show the steps for the
  device in use first, with the other kinds of device below. The Home Screen steps of FR-011 to FR-013 and of this guide
  MUST be one and the same.
- **FR-030**: Where the browser allows a site to start adding itself, the guide MUST offer a button for it. The app MUST
  NOT start this by itself, and MUST NOT let the browser show its own offer next to our hint where that can be prevented.
- **FR-031**: The guide MUST say in one or two sentences what the student gets: its own icon and window, and
  notifications. It MUST NOT promise what the app does not do, such as working without a connection.
- **FR-032**: When InTheKnow is open from the Home Screen, signed in, and notifications are not on for that device, the
  app MUST hint once that they can be turned on. FR-028 applies. This hint MUST NOT appear when the device is known not
  to support notifications (FR-033), when they are not available (FR-025), when the student refused permission, or when
  they removed that device themselves.

- **FR-033**: For setting up the app and for notifications, the app MUST tell three cases apart on the device in use:
  - *supported*: hints, buttons and settings are shown as described above;
  - *known not to be supported*: no hint is shown, and in the place of the button or setting stands a short text that it
    is not available on this device and why (for example "Your iPhone needs iOS 16.4 or later");
  - *not sure*: treated as supported. When it then turns out not to work, the app MUST say so in the same place and point
    to the steps in the guide, and MUST NOT leave the student with a button that does nothing.

**Managing and stopping**

- **FR-015**: The Notifications page MUST list devices with a recognisable name, status, time of the last notification
  and which one is the current device. Pause, resume, test and remove MUST be offered as for email addresses. The page
  MUST name devices and email addresses separately, and text about emails MUST NOT be shown for a device.
- **FR-016**: When a student with an active email address turns on a device, the page MUST say that changes keep coming by
  email too, and that the address can be paused. Turning on a device MUST NOT change any other channel.
- **FR-017**: Signing out on a device MUST remove that device's channel, before the sign-out is reported as done.
- **FR-018**: Ending one session from another device MUST remove the device that uses it. An action that ends all sessions
  of the account (004 FR-013: "sign out everywhere", a changed or reset password, two-step verification turned off, or
  an admin's action) MUST remove all its devices, also those whose session had already ended through disuse, except the
  device whose session is kept. A session that ends only through disuse MUST NOT remove its device; signing in again on
  that device ties it to the new session.
- **FR-019**: A device MUST have at most one account. Turning it on for another account, or using InTheKnow on it while
  signed in to another account, MUST end it for the first.
- **FR-020**: When the delivery service reports that a device no longer exists, the device MUST become *failing* with a
  plain reason, and its pending changes *expired* (003 FR-027). Such a device cannot recover by itself, so it MUST be
  deleted 30 days later, unless it was turned on again. Other failures are temporary and retried (003 FR-026).

**Security and privacy**

- **FR-021**: The content of a notification MUST be encrypted so that only the device can read it. The delivery services
  of browser makers (such as Apple, Google and Mozilla) carry it but MUST NOT be able to read it.
- **FR-022**: A device's delivery address MUST be treated as a secret: it is never shown, logged or returned by the API.
- **FR-023**: The server MUST validate a delivery address before it stores it and before it sends to it, and MUST NOT let
  one make it contact anything other than a public delivery service, in particular nothing on its own network.
- **FR-024**: For a device only this MUST be stored: its delivery address and encryption keys, a name made from its
  browser and system, the session it belongs to, and the fields every channel has. It is all deleted with the
  channel or the account.
- **FR-025**: The credentials to send notifications MUST be operator secrets, supplied like those of the mail server.
  Without them this channel type is unavailable (003, "Channel type configured off") and everything else works as before.
  The deployment guide MUST explain how to make and set them, and which outside addresses the server must reach.
- **FR-026**: The operator's channel overview (003 FR-030a) MUST show the state of this channel type next to email.

### Key Entities

- **Device**: a channel (003) that is one browser, or one Home Screen app, on one phone, tablet or computer. It has a
  name, a delivery address with its encryption keys (personal data, needed to deliver; FR-024), and the session it
  belongs to, needed to stop it when that session is ended on purpose.
- **Notification**: one message (003) as a device shows it: a title, a short text and the page it opens. It is not stored
  after delivery beyond the delivery status that 003 keeps.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: On a real iPhone (from the Home Screen) and a real Android phone (in Chrome, in Samsung Internet and from
  the Home Screen), a change recorded on a calendar appears as a notification with the app closed, within the same 10
  minutes as email (003 SC-006).
- **SC-002**: On each of those, tapping the notification opens the right page in 100% of tries, signed in and signed out.
- **SC-003**: Somebody who has not seen the feature turns it on by following only the steps on the page: within 3 minutes
  on an iPhone and within 1 minute on Android.
- **SC-004**: The delivery tests of spec 003 pass for devices as they do for email: the same changes, no duplicates and
  the same statuses.
- **SC-005**: For each way of ending a session in FR-017 and FR-018, 0 changes recorded afterwards appear on that device.
- **SC-006**: In a search of the logs, API responses and pages after a full test run, 0 delivery addresses are found.
- **SC-007**: With this channel type not configured, all existing tests pass and no student sees an offer to turn it on.
- **SC-008**: Every state of the Notifications page (FR-011), the guide and the hints are readable in both languages, in
  the light and dark theme, at 320 pixels wide without sideways scrolling.
- **SC-009**: Somebody who has not seen the feature gets from the hint to InTheKnow open from its own icon within 2
  minutes on an iPhone and within 1 minute on Android, by following only the guide.
- **SC-010**: On every device and page where FR-027 and FR-032 do not allow a hint, 0 hints appear; and 0 appear after
  dismissing them.

## Assumptions

- **Phones first, computers included**: Android and Apple devices come first, equally (FR-001a), but the same
  notifications work in browsers on a computer. Leaving those out would take extra work, so they are supported at a
  lower priority (User Story 6).
- **iPhone and iPad**: Apple allows web notifications from version 16.4, only for sites added to the Home Screen and only
  after a tap. This holds whichever browser added the site. Checked on 2026-12-25 against Apple's page linked in the
  issue and the browser compatibility data of MDN.
- **Limit of 5 devices**: the same number as for email addresses, enough for a phone, a tablet and a few browsers. It can
  be raised later without changing behaviour.
- **Set up as an app**: this is the website on the Home Screen, not a separate app. Signing in, pages and updates are the
  same as in the browser.
- **Interactive tutorials** (on the roadmap) are a later feature. This guide is a plain page with steps; its place in the
  settings is where later tutorials can join it.
- **Steps go out of date**: phone makers move these buttons now and then (Safari's share button, for example). The steps
  are written for the versions that are current when this is built, and corrected by hand later.
- **In addition to email**: a device does not replace email. An account keeps its own address, and the student decides
  whether to pause it.
- **Names on the lock screen**: a notification shows the lesson and the change, because that is what makes it useful.
  Hiding content on a locked screen is a setting of the phone.
- **Delivery services**: notifications travel through the service of the browser's maker; there is no way around that. It
  sees that and when a device gets a message, but not what it says.
- **No email when a device stops working**: the student sees it on the Notifications page. A student who paused email and
  removes the app gets nothing until they return, as with a failing email address today.
- **Depends on**: HTTPS on the deployed site, which it has, and the icon of spec 018, in the sizes that phones need.
- **Out of scope**: an app in the App Store or Google Play; using InTheKnow without a connection; a number on the app's
  icon; buttons or replies inside a notification; quiet hours; choosing per calendar which channel it uses; pausing
  all devices with one button; a hint to install InTheKnow on a computer; webhooks.
