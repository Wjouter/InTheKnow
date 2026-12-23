# Feature Specification: Fields keep their value after a save

**Feature Branch**: `claude/project-thread-c5q3kt`

**Created**: 2026-12-23

**Status**: Draft

**Input**: User description: "Thanks for the find, can you work on fixing that?", about the defect named under Out of
scope in [015-svelte-upgrade](../015-svelte-upgrade/spec.md): after a successful save, some forms show an empty or
switched-off field until the page is reloaded.

**Builds on**: [005-sveltekit-frontend](../005-sveltekit-frontend/spec.md) (forms that save without a page load).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - What I saved stays on screen (Priority: P1)

A student or admin changes a setting and saves it. The page says "Saved." and keeps showing what was saved. If they
change one more thing and save again, nothing else changes.

**Why this priority**: today a second save stores the emptied fields. A student can switch off the notifications of a
calendar that way without noticing, which is the one thing the app is for.

**Independent Test**: on each form of the list below, save twice without a reload, and compare the screen and what is
sent.

| Form | What goes wrong today after a save |
|---|---|
| Notifications of a calendar | the switch shows off |
| Preferences | no start page is chosen |
| A preset (personal or for everyone) | the name is empty, and so is a "name contains" condition |
| Filter of a calendar, own rules | a "name contains" condition is empty |
| Filter of a calendar, use a preset | another preset is chosen in the list |
| Sign-up settings (admin) | the allowed domains are empty |

**Acceptance Scenarios**:

1. **Given** any form of the list, **When** the user saves it, **Then** every field shows the saved value.
2. **Given** a form that was just saved, **When** the user saves it again without a change, **Then** exactly the same
   values are sent as the first time.
3. **Given** a save that is refused, **When** the message appears, **Then** the fields keep what the user typed, as
   today.

---

### User Story 2 - The invite form is ready for the next invite (Priority: P2)

An admin creates an invite and wants to create another. The form looks as it did when the page was opened.

**Why this priority**: today the form is left without a chosen kind and without a number of days, so the admin has to
fill in both again or reload. Nothing wrong is stored.

**Independent Test**: create an invite of each kind and compare the form with a freshly opened page.

**Acceptance Scenarios**:

1. **Given** the invite form, **When** an invite of either kind is created, **Then** the form is back at its starting
   values, with an empty email address and without admin rights.

---

### Edge Cases

- **A form that adds something** (a calendar, an email address, a copy of a preset, a new preset from a filter): it is
  emptied after success, as today.
- **A password or code**: it is emptied after success, as today.
- **A browser without JavaScript**: the page loads again after a save, so it never had this defect.
- **The server tidies a value while saving**, such as a domain in capitals: the stored value is shown when it differs from
  the one stored before. Otherwise the field may show what was typed until a reload. Saving again stores the same.
- **The invite is sent with Enter**: keyboard focus stays in the form.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: After a successful save, each form that edits stored values MUST show the stored values.
- **FR-002**: Saving such a form again without a change MUST send the same values.
- **FR-003**: After an invite is created, the invite form MUST return to its starting values.
- **FR-004**: Forms that add something, and password and code fields, MUST still be emptied after success.
- **FR-005**: Browser checks MUST cover FR-001 to FR-004 for every form of the list. The checks of FR-001 to FR-003 MUST
  be seen to fail before the fix.

### Out of scope

- Repairing settings that were changed by the defect. Nobody can tell them apart from a deliberate choice.
- Any change to the design, the texts, the API or the database.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: On all 6 forms of the list, 0 fields change on screen because of a save.
- **SC-002**: On all 6 forms, two saves in a row send identical values.
- **SC-003**: After creating an invite of either kind, 0 fields differ from a freshly opened page.
- **SC-004**: All existing checks still pass.

## Assumptions

- Found and measured on 2026-12-23. With the real API, a second save of a calendar's notifications stored them as off. With
  the fix they stay on.
- The defect was already there on SvelteKit 2. The released version 0.2.0 has the same code for these forms.
