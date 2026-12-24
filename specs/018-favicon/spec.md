# Feature Specification: App icon

**Feature Branch**: `claude/project-thread-b12322`

**Created**: 2026-12-24

**Status**: Draft, reviewed together with its pull request

**Input**: User description: "Design and add favicon" (InTheKnow roadmap). The app has no icon: a browser shows an empty
one in its tab, and a phone makes up its own when the app is put on the Home Screen.

**Builds on**: [005-sveltekit-frontend](../005-sveltekit-frontend/spec.md) (the web interface and the design system's
colours) and [003-notification-channels](../003-notification-channels/spec.md) (the public pages that email links open).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Find the app among browser tabs (Priority: P1)

A student has many tabs open. They find InTheKnow by its icon, without reading the titles.

**Why this priority**: every user sees the tab, on every page.

**Independent Test**: open the app next to other sites, in a light and in a dark browser, and look at the tabs.

**Acceptance Scenarios**:

1. **Given** any page of the app, signed in or not, **When** it is open in a browser, **Then** its tab shows the icon.
2. **Given** a light or a dark browser, **When** the tab is shown, **Then** the icon stands out from the tab.
3. **Given** the user bookmarks a page, **When** they look at their bookmarks, **Then** the bookmark has the icon.
4. **Given** a page that an email link opens, such as unsubscribe, **When** it is open, **Then** its tab shows the icon
   too.

---

### User Story 2 - Recognise the app on the Home Screen (Priority: P2)

A student puts the app on their phone's Home Screen and recognises it between the other apps.

**Why this priority**: fewer people do this, but mobile notifications will need it on an iPhone.

**Independent Test**: add the app to the Home Screen of a phone and look at the icon.

**Acceptance Scenarios**:

1. **Given** an iPhone, **When** the user adds the app to the Home Screen, **Then** the app's icon is shown there, sharp
   and without black corners.

### Edge Cases

- **A visitor who is not signed in**: gets the icon, not the sign-in page.
- **A browser that cannot show a scalable icon**: gets an image that shows the same icon.
- **The backend is down**: the icon still loads.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Every page of the web interface MUST have the app icon, for visitors and signed-in users.
- **FR-002**: The icon MUST use the design system's colours and be the same image everywhere.
- **FR-003**: The icon MUST be recognisable at 16 by 16 pixels, on a light and on a dark background.
- **FR-004**: A browser that asks for an icon at the usual address without being told of one MUST get the app icon.
- **FR-005**: A phone MUST get an icon that fills its whole square, so that the phone can round the corners itself.
- **FR-006**: The icon MUST come from the app's own server.

### Out of scope

- Installing the app, opening it without the browser's bars, and offline use. Mobile notifications bring what they need.
- A new logo in the page header or in the emails.
- A sign on the icon that shows the number of new changes.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 0 pages of the web interface show an empty or a browser's own icon.
- **SC-002**: The maintainer picks the icon from at least 3 designs, each shown at 16 pixels.
- **SC-003**: All icon files together are smaller than 20 KB.
- **SC-004**: All existing checks pass, and an automated check fails if the icon is missing.

## Assumptions

- One icon serves light and dark: a magenta tile stands out on both.
