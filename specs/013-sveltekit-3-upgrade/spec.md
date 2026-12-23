# Feature Specification: SvelteKit 3 upgrade

**Feature Branch**: `claude/project-thread-756b91`

**Created**: 2026-12-23

**Status**: Draft

**Input**: User description: "I want to start with the update of sveltekit and svelte." After a feasibility check,
"Yes start the spec for this upgrade": move the web interface to SvelteKit 3 and the parts it requires, and leave
the cleanup of newly deprecated Svelte syntax to a later spec.

**Builds on**: [005-sveltekit-frontend](../005-sveltekit-frontend/spec.md) (the web interface and its rules for
errors, logs and forms), [006-docker-deployment](../006-docker-deployment/spec.md) (images, settings, upgrade and
rollback), [010-event-change-history](../010-event-change-history/spec.md) (the history card) and
[011-dark-mode](../011-dark-mode/spec.md) (themes and the browser tests).

## Clarifications

### Session 2026-12-23

- Found during planning: two things that User Story 1 describes do not work today. Pressing a change whose history can
  no longer be loaded does nothing, and an open history card closes when the theme is changed in another tab. The
  upgrade fixes both. They are improvements, not differences to avoid, and FR-001 and FR-007 name them as exceptions.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The app works as it did before (Priority: P1)

A student or admin uses InTheKnow before and after the release that contains the upgrade. Every page, form,
message and address is the same. They are still signed in, with the same language and theme. Nothing tells them that
the framework underneath was replaced.

**Why this priority**: the upgrade adds nothing for students, so any difference they notice is a defect. The parts
most affected by it (the history card, asking for the password again, and messages that appear after an action) have no
browser test today, so a defect there could reach students unseen.

**Independent Test**: write browser checks for the scenarios below, run them against the version before the
upgrade, then run the same checks against the upgraded version. Both runs pass, apart from
the two known defects that the upgrade fixes (FR-007).

**Acceptance Scenarios**:

1. **Given** the changes feed, **When** a student opens a change, **Then** its history opens as a card over the feed
   and the address becomes that change's own address. Back, Escape, the close button and a click outside the card each
   close it, return to the feed at the same address as before, and put keyboard focus back on that change.
2. **Given** an open history card or history page, **When** the student switches "show all changes", **Then** the list
   changes at once, the address keeps the choice, and Back needs one press, not two.
3. **Given** the history of a change that cannot be loaded, **When** the student opens it from the feed, **Then** they
   see the matching error page, not an empty card or a press that does nothing (which is what happens today).
4. **Given** an action that needs a recent confirmation of identity, **When** the user submits it, **Then** they are
   asked for their password (and code when 2FA is on) and the original action then completes with what they had filled
   in. A wrong password keeps the question open with a message.
5. **Given** an action that ends on another page, such as removing a calendar, **When** it succeeds, **Then** that
   page shows the confirmation message once. It does not come back after a reload or Back.
6. **Given** recovery codes or a new invite link that are shown only once, **When** the user tries to leave the page,
   **Then** they are warned first.
7. **Given** a page the user may not see, a page that does not exist, or an API that cannot be reached, **When** the
   page is opened directly or through a link in the app, **Then** the same error page is shown as before, in the
   user's language.
8. **Given** a person who is signed in and has chosen a language and theme, **When** the new version is released,
   **Then** they are still signed in with the same language and theme.
9. **Given** a browser without JavaScript, **When** the user signs in, saves a form, or changes language or theme,
   **Then** it works as before.

---

### User Story 2 - The operator upgrades like any other release (Priority: P1)

The operator installs the release by following the upgrade steps in DEPLOY.md. They do not change `.env`, the reverse
proxy or the database. If something is wrong, they go back to the previous version the same way as always.

**Why this priority**: some settings and server behaviour are handled by the replaced parts. A release that builds
but does not answer requests would take the whole web interface down.

**Independent Test**: build the web image, start it with the shipped stack definition and an existing `.env`, open
the app through a proxy as DEPLOY.md describes, sign in and save a form. Then roll back to the previous image and
sign in again.

**Acceptance Scenarios**:

1. **Given** a working installation, **When** the operator upgrades with their existing settings, **Then** the web
   interface starts, reports healthy and answers requests.
2. **Given** the upgraded app behind the documented proxy, **When** a user submits a form from the app itself, **Then**
   it is accepted. **When** another site submits the same form, **Then** it is refused.
3. **Given** the upgraded app, **When** its log is read after normal use, **Then** a refusal the app expects (not
   found, not allowed, not in this account, API unavailable) adds no error line it did not add before, and an
   unexpected error is logged with a readable description.
4. **Given** any error, **When** it is logged, **Then** the line holds no email address, account, query string, token
   or IP address.
5. **Given** the upgraded version, **When** the operator rolls back, **Then** the previous version works without
   repairing data or settings.

---

### User Story 3 - The project can take updates again (Priority: P2)

The maintainer gets security fixes through Dependabot pull requests. Today the SvelteKit one fails at installation and
cannot be merged as it is, while the installed SvelteKit, server adapter and Vite versions have known vulnerabilities.

**Why this priority**: this is the reason for the upgrade. It comes after the first two because it is worth nothing if
the app breaks.

**Independent Test**: from a clean checkout, install, check, test and build the web interface with the project's
standard commands, and look at the open Dependabot pull requests afterwards.

**Acceptance Scenarios**:

1. **Given** a clean checkout, **When** the dependencies are installed from the lockfile, **Then** there are no
   version conflicts and no option is needed to ignore them.
2. **Given** the upgraded project, **When** CI runs, **Then** every check passes with the same strictness as before:
   no check is removed, skipped or loosened, and warnings still fail the check.
3. **Given** the upgraded project, **When** its checks, tests and build run, **Then** none of them reports use of
   something SvelteKit 3 has deprecated.
4. **Given** the merged upgrade, **When** the maintainer looks at Dependabot pull request 35, **Then** it is no longer
   needed.
5. **Given** the upgraded project, **When** its installed packages are checked against the public list of known
   vulnerabilities, **Then** none is reported.

---

### Edge Cases

- **A page is open in the browser during the release**: the user's next click may load the new version with a full
  page load. It must not leave them on a broken or blank page.
- **A form was filled in before the release and submitted after it**: it is handled normally, or the user sees a
  normal error page. It is not silently lost.
- **The theme changes in another tab while the history card is open**: the theme follows, as in 011, and the card
  stays open and usable. Today the card closes.
- **A link to the page the user is already on**: SvelteKit 3 refreshes the page's data where the old version did
  nothing. This one difference is accepted.
- **A destination that is not a page of the app**: a "return to" address taken from a link still only leads to pages
  of the app, and never to another site.
- **A package version forced for the old framework**: the `cookie` override in place today lets the new version build
  but makes the server fail on requests. A successful build alone is therefore not proof that the upgrade works.

## Requirements *(mandatory)*

### Functional Requirements

**Behaviour that stays the same**

- **FR-001**: Every page address, form, text, message and screen MUST be the same as before the upgrade, except for
  the link-to-the-current-page difference named under Edge Cases and the two fixed defects named in FR-007.
- **FR-002**: Existing sessions and the stored language and theme choices MUST stay valid across the upgrade and
  across a rollback.
- **FR-003**: Everything that works without JavaScript today MUST keep working without it.
- **FR-004**: Every refusal MUST show the same error page as before, both on a direct visit and on navigation inside
  the app (005 FR-041).
- **FR-005**: Protection against requests from other sites (005 FR-005), the security headers and the content security
  policy MUST be at least as strict as before.

**Proof**

- **FR-006**: Automated browser checks MUST be added for the history card, the "show all changes" switch, the
  confirmation of identity, messages shown after a redirect, the warning before leaving one-time codes, and the error
  pages.
- **FR-007**: The checks of FR-006 MUST pass on the version before the upgrade before they are used to judge the
  upgraded version. The same checks, unchanged, MUST pass on the upgraded version. The exceptions are the checks for
  the two defects of today (the error page for a history that cannot be loaded, and the card that closes when another
  tab changes the theme): they MUST be seen to fail before the upgrade and pass after it.
- **FR-008**: The built server MUST be started and MUST answer real requests as part of the checks, because a build
  can succeed while the server fails.

**Operation**

- **FR-009**: The release MUST work with an existing `.env`, proxy configuration and database, without changes.
- **FR-010**: Expected refusals MUST NOT add error lines that were not there before. Unexpected errors MUST be logged
  with a readable type and description.
- **FR-011**: Logs MUST keep to 005 FR-047. In particular, the email address that belongs to a "not in this account"
  refusal MUST NOT be logged.
- **FR-012**: DEPLOY.md and the other documentation MUST be corrected wherever the upgrade makes them wrong.

**Versions**

- **FR-013**: The web interface MUST run on the current stable SvelteKit 3 release, together with the versions of
  the server adapter, TypeScript and build tool that it requires. No preview version may be used.
- **FR-014**: Svelte MUST be updated to the newest 5.61 release and held below 5.62 until the follow-up spec, because
  5.62 adds deprecation warnings that fail the project's check. If a security fix only exists in 5.62 or later, the
  hold ends and the follow-up spec goes first.
- **FR-015**: Exceptions that were only needed for the old version, such as the forced `cookie` version, MUST be
  removed.
- **FR-016**: The project's own code MUST NOT use anything SvelteKit 3 has deprecated.
- **FR-017**: No new runtime dependency may be added. Every dependency MUST keep a GPL-3.0-compatible license and be
  pinned in the lockfile.
- **FR-018**: No installed package may have a known vulnerability for which a fixed version is available.

### Out of scope

- Replacing the Svelte syntax that is deprecated from 5.62 (`use:`, `class:` and `{@const}`, 51 places). That is the
  follow-up spec, which also removes the hold of FR-014.
- New SvelteKit 3 features that the app does not need, including the experimental remote functions.
- Any change to the design, the backend, the API or the emails.
- Updating dependencies the upgrade does not require.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: All browser and unit checks that exist today (186 and 241) still pass, and none is removed or skipped.
- **SC-002**: Each of the six areas in FR-006 has at least one automated check that passes on both the old and the
  new version, and the 2 checks for the known defects pass on the new version.
- **SC-003**: The operator changes 0 settings to upgrade and 0 to roll back.
- **SC-004**: 0 signed-in users have to sign in again because of the release.
- **SC-005**: Opening each kind of expected refusal once adds 0 error lines that the old version did not add, and 0
  log lines contain personal data.
- **SC-006**: A clean installation, check, test run and build finish with 0 errors, 0 warnings from the project's own
  code and 0 version conflicts.
- **SC-007**: After the merge, 0 known vulnerabilities are reported for the installed packages of the web interface, and
  0 open Dependabot pull requests are blocked by the SvelteKit version.

## Assumptions

- SvelteKit 3 is stable: [version 3.0 was released on 1 October 2026](https://svelte.dev/blog/sveltekit-3-is-here).
  Version 3.7.0 was current on 2026-12-23. The plan checks again which version is current.
- The upgrade was tried in a throwaway copy on 2026-12-23. The type check, the build and all existing tests passed after
  small fixes. The Docker image and the real backend were not part of that trial, so User Story 2 covers them.
- The `ORIGIN` setting keeps working. The migration guide calls it removed, but it was restored in a later release of
  the server adapter and worked in the trial.
- The app keeps Node 24, which is newer than the minimum SvelteKit 3 asks for.
- The upgrade ships as one release. There is no period in which both versions run side by side.
- On 2026-12-23 `npm audit` reported known vulnerabilities in the installed SvelteKit 2.70.3, server adapter 5.5.7 and
  Vite 8.3.5. Updates within the current major versions fix some of them. Four SvelteKit ones are only fixed in version 3.
  The app does not appear to use the features those four concern, so this work is not urgent because of them.
- Dependabot pull request 36 (Vite) may be merged before this work or be replaced by it. Either order works.
- Number 012 belongs to the dark email spec on its own branch. It also adds a setting to the Preferences page. The
  two can be built in either order; the second one adapts a few files of the web interface.
