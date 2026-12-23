# Feature Specification: Label hint and local email links

**Feature Branch**: `claude/project-thread-ssv6j0`

**Created**: 2026-12-23

**Status**: Draft, reviewed together with its pull request

**Input**: User description: "can you see if you can find a fix for the two small bugs". The bugs were found while
testing 014: the hint under a calendar's label names the label itself, and the unsubscribe links in emails give "page
not found" when the whole app runs locally in containers.

**Builds on**: [003-notification-channels](../003-notification-channels/spec.md) (the label, the name emails use, and the
public confirm, decline and unsubscribe pages) and [005-sveltekit-frontend](../005-sveltekit-frontend/spec.md) (the
notifications page of a calendar).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The hint names what an empty label gives (Priority: P1)

A student gave a calendar the label "Minor robotics". Under the label field the page says: leave it empty to use
"Minor robotics". That is the label they would be clearing. They need to see the calendar's own name there.

**Why this priority**: every user with a label sees a wrong statement on this page.

**Independent Test**: give a calendar a label, open its notifications page and read the hint. Then clear the label and
check that the calendar gets the name that the hint promised.

**Acceptance Scenarios**:

1. **Given** a calendar with a label, **When** the user opens its notifications page, **Then** the hint names the
   calendar's own name and not the label.
2. **Given** a calendar without a label, **When** the user opens the page, **Then** the hint names the calendar's own
   name, as today.
3. **Given** the page is open, **When** the user saves a new label, **Then** the hint still names the calendar's own
   name.
4. **Given** the hint names a certain name, **When** the user clears the label and saves, **Then** the calendar is
   shown under that name.

---

### User Story 2 - Email links work in the local try-out (Priority: P2)

The maintainer starts the whole app in containers to try it, opens an email in the local mailbox and clicks the
unsubscribe link. Today that gives "page not found", so this part of the app cannot be tried this way.

**Why this priority**: it only affects trying the app locally. On a server the links work.

**Independent Test**: start the whole app in containers, send a test email to an address and follow its links.

**Acceptance Scenarios**:

1. **Given** the app started in containers, **When** the maintainer follows the unsubscribe link of an email, **Then**
   the unsubscribe page opens, and its button stops the emails to that address.
2. **Given** a confirmation email for a new address, **When** the maintainer follows the confirm or the decline link,
   **Then** that page opens and its button works.
3. **Given** any other link in an email, **When** it is followed, **Then** it opens the web interface, as today.
4. **Given** the local development setup of the quickstart is in use without the containers for the whole app, **When**
   the maintainer starts the API by hand, **Then** it still starts on its usual address.

### Edge Cases

- **A calendar whose feed has no name**: the hint names the calendar's host, which is what emails then use.
- **An email sent before this change**: its links keep the old address and still fail in the local try-out.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The hint under the label MUST name what emails use when the label is empty: the feed's calendar name,
  else the calendar's host.
- **FR-002**: The name that emails and other pages show for a calendar MUST NOT change.
- **FR-003**: In the whole-app container setup for local use, the confirm, decline and unsubscribe links in emails MUST
  open the matching page without any extra step.
- **FR-004**: That setup MUST NOT make the backend reachable from other machines.
- **FR-005**: The production setup and the application's behaviour on a server MUST NOT change for the links.
- **FR-006**: The quickstart MUST no longer say that unsubscribe links do not work in the container setup.

### Out of scope

- Other texts on the notifications page, and the look of the public pages.
- Links in emails that were sent before this change.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: For a calendar with a label, the hint and the name after clearing the label are equal in every case.
- **SC-002**: In the local container setup, 3 of the 3 kinds of links (confirm, decline, unsubscribe) open their page.
- **SC-003**: All existing checks pass, and an automated check fails if the hint shows the label again.

## Assumptions

- The local container setup is for one person on their own machine.
- Pull requests 39 (.NET 11) and 40 (Svelte) are open. This change must merge with both in any order.
