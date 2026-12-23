# Feature Specification: .NET 11 backend upgrade

**Feature Branch**: `claude/project-thread-n41k1z`

**Created**: 2026-12-23

**Status**: Draft

**Input**: User description: "could we while the sveltekit update is happening also start with an update of the backend
to .net 11 and update its dependencies? Or is it something we should wait for after this is done?"

**Builds on**: [001-ical-change-detection](../001-ical-change-detection/spec.md) (how changes are found),
[004-accounts-login](../004-accounts-login/spec.md) (passwords and sessions) and
[006-docker-deployment](../006-docker-deployment/spec.md) (images, settings, upgrade and rollback)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The app works as it did before (Priority: P1)

A student uses InTheKnow before and after the release that contains the upgrade. They stay signed in, their password
still works, and their timetable, history, filters and emails are the same. They get no message about a change that
did not happen, apart from the one rare case named under Edge Cases.

**Why this priority**: the upgrade adds nothing for students, so any difference is a defect. A false change message is
the worst one, because trustworthy messages are what the app is for.

**Independent Test**: fill a database with the version before the upgrade, start the upgraded version on it, and check
the same calendars again without changing them. No change is recorded and no message is sent.

**Acceptance Scenarios**:

1. **Given** calendars checked by the old version, **When** the upgraded version checks the same unchanged calendars,
   **Then** it records no changes and sends no messages.
2. **Given** a password and a session created by the old version, **When** the user returns after the upgrade, **Then**
   the session still works, and the password is accepted at the next sign-in.
3. **Given** a user with two-step verification, **When** they sign in after the upgrade, **Then** their authenticator
   app and unused recovery codes still work.
4. **Given** the same change, **When** the old and the upgraded version each make the email in English and in Dutch,
   **Then** the texts, dates and times are the same.

---

### User Story 2 - The operator upgrades like any other release (Priority: P1)

The operator follows the usual upgrade steps of DEPLOY.md with their existing settings and database. If something is
wrong, they go back to the previous version.

**Why this priority**: the app is only useful if it starts. The new version also sets a requirement for the server's
processor, which the operator must be able to check before upgrading.

**Independent Test**: start the old image on an empty database, replace it with the new image, use the app, then put the
old image back. All three starts succeed.

**Acceptance Scenarios**:

1. **Given** a working installation, **When** the operator upgrades with their existing `.env`, **Then** the API starts,
   reports healthy and answers requests.
2. **Given** the upgraded version has run on the database, **When** the operator puts the previous image back, **Then**
   it starts and works. This upgrade itself changes nothing in the database's structure.
3. **Given** a server with an Intel or AMD processor, **When** the operator reads the requirements in DEPLOY.md,
   **Then** they find which processors are too old and a command that checks theirs.
4. **Given** the upgraded version, **When** the operator runs the `make-admin` command, **Then** it works as before.

---

### User Story 3 - The backend stays on current versions (Priority: P2)

The maintainer wants the backend and its packages on current releases, so that later updates are small.

**Why this priority**: this is the reason for the work, but it is worth nothing if the app breaks. It is not urgent: the
current version is supported until the same day as the new one (see Assumptions).

**Independent Test**: from a clean checkout with only the .NET 11 SDK, restore, build and test with the commands in the
README.

**Acceptance Scenarios**:

1. **Given** a clean checkout, **When** the packages are restored from the lockfiles, **Then** the restore succeeds
   without changing them.
2. **Given** the upgraded backend, **When** CI runs, **Then** every check passes as strictly as before: no test is
   removed, skipped or loosened, and warnings still fail the build.
3. **Given** the README and the quickstart, **When** a contributor follows them, **Then** they install the right SDK.

---

### Edge Cases

- **An event text that contains a backslash followed by the letter n** (written `\\n` in the calendar file, such as in a
  file path): the current calendar package reads it wrongly as a line break. The new version of that package reads it
  correctly. For such an event the text differs once from what is stored, so subscribers can get one change message
  after the upgrade. This is accepted: it is rare, it happens once, and the text becomes right.
- **A server with a processor from before about 2009**: .NET 11 does not start on it. ARM servers are not affected.
- **A background task fails unexpectedly**: the app stops, as today, but now reports failure to the system instead of a
  normal exit. The shipped stack restarts it in both cases.
- **A release that also contains a feature with a migration**: going back then needs the backup, as DEPLOY.md already
  says. The promise in User Story 2 covers only this upgrade.
- **Tests pass on the build machine but not in the image**: the new image has a newer operating system with newer
  language data. The tests must therefore also run on that system.

## Requirements *(mandatory)*

### Functional Requirements

**Behaviour that stays the same**

- **FR-001**: Every API address, response, setting, email and log rule MUST be the same as before the upgrade.
- **FR-002**: A calendar that did not change MUST NOT produce a change after the upgrade, except for the case of the
  backslash named under Edge Cases.
- **FR-003**: Existing sessions, passwords, two-step verification and unsubscribe links MUST stay valid across the
  upgrade and across a rollback.
- **FR-004**: The protection against fetching internal addresses, the limits on requests and the trusted proxy rules
  MUST be at least as strict as before.

**Proof**

- **FR-005**: An automated test MUST cover how a backslash followed by an n is read in an event text, so that the
  accepted difference is recorded.
- **FR-006**: The full test suite MUST pass on the operating system of the published image, not only on the build
  machine.
- **FR-007**: The upgrade and the rollback of User Story 2 MUST be run with the real images on one database.
- **FR-008**: The published lists of breaking changes of .NET 11, ASP.NET Core 11 and Npgsql 11 MUST be read in full
  during planning, and each entry that touches this app MUST be named in the research with what is done about it.

**Operation**

- **FR-009**: The release MUST work with an existing `.env`, stack definition and database, without changes.
- **FR-010**: DEPLOY.md MUST name the processor requirement and how to check it. The release notes MUST repeat it.
- **FR-011**: The README, the quickstart and every other current document MUST name the right .NET version. Specs of
  earlier features are history and stay as they are.

**Versions**

- **FR-012**: The backend, its tests, its image and CI MUST all use .NET 11. No preview version may be used.
- **FR-013**: Every direct package of the backend and its tests MUST be on its newest stable release.
- **FR-014**: No new package may be added. Every package MUST keep a GPL-3.0-compatible license and be pinned in the
  lockfiles.

### Out of scope

- Using new .NET 11 or C# features in existing code.
- The web interface, which [the SvelteKit 3 upgrade](https://github.com/Wjouter/InTheKnow/pull/38) (013) changes.
- PostgreSQL, which stays on version 18, and the versions of the GitHub Actions.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: All 489 backend tests that exist today are still there, and the 482 that run by default pass, both on the
  build machine and on the operating system of the image.
- **SC-002**: Checking every example calendar in the tests with the old and then the new version gives 0 changes.
- **SC-003**: The operator changes 0 settings to upgrade and 0 to roll back.
- **SC-004**: 0 signed-in users have to sign in again, and 0 users have to reset their password.
- **SC-005**: A clean restore, build and test run finish with 0 errors and 0 warnings.
- **SC-006**: 0 direct packages of the backend have a newer stable release on the day of the merge.

## Assumptions

- **It does not have to wait for the SvelteKit 3 upgrade.** On 2026-12-23 that pull request changed files in
  `frontend/`, its own spec folder, `compose.yaml` and `QUICKSTART.md`. Only `QUICKSTART.md` also changes here, in
  another place. The two can be merged in either order. Its optional `app` profile in `compose.yaml` builds the API from
  `backend/Dockerfile`, so that file keeps its name and place, and the profile is tried once both are merged.
  If both go into one release, a problem is harder to trace, so releasing them separately is preferred.
- **It does not extend support.** [Microsoft supports](https://dotnet.microsoft.com/platform/support/policy/dotnet-core)
  both .NET 10 and .NET 11 until 14 November 2028. The gain is current packages and a smaller step to .NET 12.
- **Files that others could also change**: `.github/workflows/ci.yml` (only the backend job changes here), `README.md`,
  `QUICKSTART.md` and `DEPLOY.md`. The dark email feature (012) will change backend code but no version, so whichever
  comes second only has to run the tests again.
- **The upgrade was tried in a throwaway copy** on 2026-12-23 with .NET 11.0.1, and needed no change to the code:
  - 482 tests passed and 7 were skipped, on both the old and the new version. The new version also passed on the
    operating system of the new image.
  - The example calendars gave identical results. A made-up calendar showed the difference with the backslash.
  - The new version accepted a password stored by the old version, and the other way round.
  - Old image, new image and old image again all started on one database, and its structure stayed the same.
- **Versions in the trial**: Npgsql 10.0.3 to 11.0.0, Ical.Net 5.2.3 to 5.2.4, xunit.v3 4.0.1 to 4.0.4,
  Microsoft.AspNetCore.Mvc.Testing 10.0.12 to 11.0.1 and Microsoft.Extensions.TimeProvider.Testing 10.10.0 to 11.1.0.
  Otp.NET 1.4.1 is already the newest. The plan checks again which versions are current.
- **Not covered by the trial**: real calendars, sending email through a real mail server, ARM, and Microsoft's and
  Npgsql's full lists of breaking changes, of which only summaries could be read. FR-008 covers the lists.
- The image grows from about 346 MB to 395 MB on disk. This is accepted.
- [The processor requirement](https://learn.microsoft.com/en-us/dotnet/core/compatibility/jit/11/minimum-hardware-requirements)
  is x86-64-v2 for Intel and AMD. For ARM on Linux nothing changes.
