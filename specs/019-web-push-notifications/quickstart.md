# Quickstart: check mobile web notifications

## Automated

```bash
dotnet test --project backend/InTheKnow.Tests -- --filter-class "*WebPushChannelTests" --filter-class "*DeviceTests" --filter-class "*DeliveryTests"
```

Expected: the example of RFC 8291 matches; every way to end a session removes the device, and disuse does not (SC-005); the
delivery tests pass for email and for devices (SC-004); no address in logs or responses (SC-006).

```bash
cd frontend && npm test && npm run check && npm run test:e2e
```

Expected: the table of browsers (research R11), every state of the Notifications page in two languages, two themes and at 320
pixels (SC-008), the hints (SC-010), and a message that shows and opens the right page.

## On your computer

1. `dotnet run --project backend/InTheKnow make-push-key`, and set the result as `InTheKnow:Notifications:WebPush:PrivateKey` in
   user secrets, with `PublicBaseUrl`. `localhost` counts as secure, so no certificate is needed.
2. Start the API and the frontend, sign in, open Settings, Notifications, and turn on this device.

Expected: "Notifications work" appears. **Send a test** shows another. Signing out removes the device.

## Real phones (needed before a release, FR-001a)

A phone needs `https`, so use a deployed test instance. Do each step on an **iPhone** (Safari) and on an **Android phone**
(Chrome, and once more in Samsung Internet).

| # | Step | Expected | Checks |
|---|---|---|---|
| 1 | Open InTheKnow signed in | the hint to set up the app | FR-027 |
| 2 | Follow the guide to the end | InTheKnow opens from its icon, without an address bar; time it | SC-009 |
| 3 | Compare every word and symbol in the guide with the phone | the same | FR-012a, FR-013 |
| 4 | Turn on notifications by following the page; time it | "Notifications work" | SC-003 |
| 5 | Close the app, change a lesson in the test calendar | a notification within 10 minutes | SC-001 |
| 6 | Change five or more lessons at once; look at the notification collapsed, and after a long press (iPhone) or the arrow (Android) | what changed is readable; write down how many lines each phone shows, and adjust the maximum of 10 if fewer or more make sense | FR-006 |
| 7 | Tap it, signed in; again after the session ended | the change opens, the second time after signing in | SC-002 |
| 8 | Android: turn on in the browser, without the app | works | US2-4 |
| 9 | Refuse permission, open the page | steps to allow it, and they work | US2-5 |
| 10 | Sign the phone out from a computer, change a lesson | nothing appears | SC-005 |
| 11 | Delete the app or block notifications, change a lesson | the device shows "Not delivered" on a computer | US4-4 |
| 12 | Walk through signing in, calendars, changes and settings in the app | no dead ends, nothing under the edges of the screen | FR-005 |
