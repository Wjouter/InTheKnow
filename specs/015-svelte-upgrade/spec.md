# Feature Specification: Svelte upgrade

**Feature Branch**: `claude/project-thread-c5q3kt`

**Created**: 2026-12-23

**Status**: Approved by Wouter on 2026-12-23, including User Story 3

**Input**: User description: "Then we can start with the svelte version upgrade." This is the follow-up that spec 013
announced: move the web interface to the newest Svelte, replace the syntax that Svelte has deprecated since 5.62, and
end the hold on 5.61.

**Builds on**: [013-sveltekit-3-upgrade](../013-sveltekit-3-upgrade/spec.md) (the hold in FR-014, and the browser checks
that guard an upgrade), [005-sveltekit-frontend](../005-sveltekit-frontend/spec.md) (forms, fonts and the content
security policy) and [011-dark-mode](../011-dark-mode/spec.md) (themes and contrast checks).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The app works as it did before (Priority: P1)

A student or admin uses InTheKnow before and after the release. Every page looks the same and every form does the same.

**Why this priority**: the upgrade adds nothing for students, so any difference they notice is a defect. The change
touches 34 forms, which is nearly every place where a user can save something.

**Independent Test**: write browser checks for the scenarios below that have none, run them on the version before the
upgrade, then run the same checks on the upgraded version. Both runs pass.

**Acceptance Scenarios**:

1. **Given** any form in the app, **When** the user submits it, **Then** the result appears without a full page load,
   the button is disabled while the request runs, and keyboard focus stays where it was.
2. **Given** an action with a confirmation dialog, such as removing a calendar, **When** the user confirms, **Then**
   the dialog closes and the action runs once. **When** they cancel, **Then** nothing is sent.
3. **Given** a personal preset that calendars follow, **When** the user saves it with the button or with Enter,
   **Then** they are asked to confirm first. Cancelling sends nothing and keeps what they typed. Confirming saves once.
4. **Given** an action that needs a recent confirmation of identity, **When** the user gives their password, **Then**
   the original action completes with what they had filled in.
5. **Given** the rule editor with several rules, **When** the user adds, moves or removes a rule, **Then** the rule
   numbers, labels and error marks belong to the right rule, and the saved rules are the ones on screen.
6. **Given** an element whose look depends on its state (a hidden or low-priority change, the opened entry in a history,
   a removed event's name, an unmet password rule, an inactive or invalid rule, a disabled switch, a clickable card),
   **When** it is shown in either theme, **Then** it looks as it did before.
7. **Given** a browser without JavaScript, **When** the user submits a form, **Then** it works as before.

---

### User Story 2 - The project can take Svelte updates again (Priority: P1)

The maintainer gets Svelte fixes through normal updates. Today Svelte is held at 5.61, because 5.62 and later report 51
uses of deprecated syntax and the project's check fails on warnings.

**Why this priority**: this is the reason for the work. While the hold is there, a security fix in a newer Svelte
cannot be installed without doing this work first, under time pressure.

**Independent Test**: from a clean checkout, install, check, test and build the web interface with the project's
standard commands on the new version.

**Acceptance Scenarios**:

1. **Given** a clean checkout, **When** the dependencies are installed from the lockfile, **Then** there are no version
   conflicts and the installed Svelte is the newest stable version.
2. **Given** the upgraded project, **When** CI runs, **Then** every check passes, warnings still fail the check, and no
   warning is silenced.
3. **Given** a later compatible Svelte release, **When** the maintainer updates, **Then** the version range allows it.

---

### User Story 3 - No blocked fonts (Priority: P3)

*Proposed during the SvelteKit 3 work and accepted by Wouter on 2026-12-23.*

A visitor opens a page and the browser loads only fonts that the site allows. Today six small font files are built into
the stylesheet, and the site's own security policy blocks them. Every full page load reports six errors in the
browser's console.

**Why this priority**: visitors see no difference in the text, because the blocked files hold rare characters or are
spare copies. The gain is a clean console, in which a real error stands out, and a smaller stylesheet: about 4 kB
instead of 22 kB compressed, on the first visit.

**Independent Test**: open the public pages with the browser console open and look for blocked fonts.

**Acceptance Scenarios**:

1. **Given** any page, **When** it loads, **Then** the browser reports no resource blocked by the security policy.
2. **Given** text with accented letters, as in Dutch or Polish names, **When** it is shown, **Then** it uses the app's
   own font as before.

---

### Edge Cases

- **A page is open in the browser during the release**: the user's next click may cause a full page load. It must not
  leave them on a broken or blank page.
- **A form is submitted twice quickly**: it behaves as before the upgrade.
- **A form whose data changes while it is open**, such as a list that refreshes after a save: the form keeps working
  without a reload and sends one request per submit.
- **Svelte releases a newer version before this is built**: the newest stable one is used, and any new warning it gives
  is solved in the code.

## Requirements *(mandatory)*

### Functional Requirements

**Behaviour that stays the same**

- **FR-001**: Every page, form, text, message and state-dependent style MUST be the same as before the upgrade.
- **FR-002**: Everything that works without JavaScript today MUST keep working without it.
- **FR-003**: Browser checks MUST be added for the confirmation before saving a preset that calendars follow, for a
  confirmation dialog (confirm and cancel), and for adding, moving and removing rules. They MUST pass on the version
  before the upgrade and, unchanged, on the upgraded version.

**Versions and code**

- **FR-004**: The web interface MUST run on the newest stable Svelte 5 release. No preview version may be used.
- **FR-005**: The hold below 5.62 (013 FR-014) MUST be removed, so that later compatible releases are allowed.
- **FR-006**: The project's own code MUST NOT use syntax or functions that the installed Svelte or SvelteKit reports as
  deprecated.
- **FR-007**: The check MUST keep failing on warnings, and no warning may be suppressed to make it pass.
- **FR-008**: No new dependency may be added, and no installed package may have a known vulnerability for which a fixed
  version is available.

**Fonts**

- **FR-009**: Pages MUST NOT contain or request a font that the content security policy blocks, and a browser check MUST
  fail if a page reports a blocked resource.
- **FR-010**: The content security policy MUST NOT be loosened to reach FR-009.

### Out of scope

- A defect that is there before and after the upgrade, found while writing the checks: after a successful save, some
  forms show an empty or switched-off field until the page is reloaded (a preset's name, the notification switch of a
  calendar, the start page choice, the allowed domains for sign-up).
- New Svelte features that the app does not need.
- Updating packages that Svelte does not require, such as TypeScript 7, the icon set and the test tools.
- Any change to the design, the backend, the API or the emails.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: All browser and unit checks that exist today still pass (209 and 245), and none is removed or
  skipped.
- **SC-002**: Each area named in FR-003 has at least one check that passes both before and after the upgrade.
- **SC-003**: A clean installation, check, test run and build finish with 0 errors, 0 warnings (51 today on the new
  version) and 0 version conflicts.
- **SC-004**: The operator changes 0 settings to upgrade or to roll back, and 0 users have to sign in again.
- **SC-005**: 0 blocked fonts are reported on any page (6 per page load today).

## Assumptions

- Svelte 5.63.0 was the newest version on 2026-12-23, released on 2026-12-20. The plan checks this again.
- The installed SvelteKit 3.7.0 already supports the replacement for the deprecated form syntax, so SvelteKit does not
  need an update.
- The upgrade was tried in a throwaway copy on 2026-12-23 with Svelte 5.63.0. The 51 places are 34 forms, 14
  state-dependent styles and 3 template constants. After replacing them, the check gave 0 warnings, the build succeeded
  and all 209 browser and 245 unit checks passed. The real backend and the fonts were not part of that trial.
- The font errors were measured on three public pages of the built app, in Chromium.
- The .NET 11 work (014, pull request 39) does not change the web interface, so the two can be merged in either order.
- The dark email spec (012, on its own branch) may change the same files of the web interface. The second one to be
  merged adapts.
