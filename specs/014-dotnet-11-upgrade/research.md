# Research: .NET 11 backend upgrade

Checked on 2026-12-23. "Trial" means a throwaway copy of `main` (782afb8) with the versions of R1.

## R1. Versions

**Decision**:

| Part | From | To |
|---|---|---|
| Target framework, SDK and image tags, CI | 10.0 | 11.0 |
| Npgsql | 10.0.3 | 11.0.0 |
| Ical.Net | 5.2.3 | 5.2.4 |
| Otp.NET | 1.4.1 | 1.4.1 (newest) |
| xunit.v3 | 4.0.1 | 4.0.4 |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.12 | 11.0.1 |
| Microsoft.Extensions.TimeProvider.Testing | 10.10.0 | 11.1.0 |

**Rationale**: the newest stable release of each on NuGet. The trial needed no change to the code and built with 0
warnings. The app itself has the same four packages as before (NodaTime 3.2.2 comes with Ical.Net), so no license is new.

**Alternatives considered**: keeping Ical.Net on 5.2.3 avoids R3, but keeps wrong texts and leaves the difference for a
later update. Ical.Net 6 is a preview.

## R2. Breaking changes that touch this app

All entries of [.NET 11](https://learn.microsoft.com/en-us/dotnet/core/compatibility/11),
[ASP.NET Core 11](https://learn.microsoft.com/en-us/aspnet/core/breaking-changes/11/overview) and
[Npgsql 11](https://www.npgsql.org/doc/release-notes/11.0.html) were read. Microsoft calls its .NET list unfinished. These
touch code or settings the app has:

| Change | Where | What is done |
|---|---|---|
| Unusual IPv6 links are refused (`[..]extra`, `[../64]`, octal parts, odd zone names) | A link that is added, and every stored link at startup | Nothing. The app stores links in normalised form. 20 kinds of links stored by .NET 10, these included, gave the same address and calendar identity on .NET 11. Adding such a link now gives "invalid link" |
| x86-64-v2 processor required | The server | DEPLOY.md names it (FR-010) |
| A failed background service makes the app exit with an error | `Checker`, `Notifier` | Nothing. Both catch errors in their loop, and the stack has `restart: always` |
| An empty string in *chained* configuration overrides earlier values | `.env` gives empty mail settings | Nothing. The app reads environment variables directly, not chained. The trial image started with empty mail settings |
| Cross-site request check, on by default | All POST, PUT and DELETE routes | Nothing. It only acts on routes that read a form. This API reads JSON, and `/n/…` turns the check off for one-click unsubscribe. Both images answered cross-site requests the same |
| Stricter HTTP/1.1: the connection closes after a request with both length headers | Behind the proxy | Nothing. Normal clients don't send both |
| At most two certificates are downloaded to complete a chain on Linux | Fetching calendars from badly configured servers | Accepted. Such a server shows up as a failing calendar |

Not used here, so no effect: the entries about zip, tar, rounding, `DateOnly` parsing, Blazor, MVC, OpenAPI, OpenID
Connect, passkeys, MAUI, native AOT and Windows, and Npgsql's multiplexing, large objects, dependency injection package
and `Application Name`.

## R3. Texts with a backslash

**Decision**: accept the difference and record it with a test.

**Rationale**: in a calendar file, `\\n` means a backslash and an n. Ical.Net 5.2.3 turned it into a backslash and a line
break; 5.2.4 reads it correctly. An event with such a text is reported as changed once. The example calendars in the
tests gave identical results on both versions.

**Alternatives considered**: silently updating the stored texts at the first check. That is code for a rare, one-time
case and could hide a real change.

## R4. The new operating system in the image

**Decision**: keep the plain `aspnet:11.0` tag, which is Ubuntu 26.04 (it was 24.04), and run the test suite once in the
SDK image of the same system.

**Rationale**: the image still has bash, language data, time zones and the same user, which the stack needs. The language
data is newer: one long English date format got an extra comma, but the app doesn't use that format. The full suite,
including the email snapshots, passed there. The image grows from 346 to 395 MB.

**Alternatives considered**: running CI in the SDK image for good. It adds a moving part to guard one release. A smaller
image lacks bash or the language data (specs/006 research R4).

## R5. Performance

Measured on one machine, 3 runs each, mean: first check of 5,000 calendars 44.7 s and 44.3 s, checking them again 32.1 s
and 32.6 s, for .NET 10 and 11. A password hash takes 113 and 114 ms (median). No speed is promised or lost.

## R6. Order of work

**Decision**: one commit with the test of R3 and the upgrade.

**Rationale**: the test describes the new behaviour, so it fails on 5.2.3. It is run there once to see it fail.
