# Quickstart: checking the .NET 11 upgrade

Needs the .NET 11 SDK and Docker. Run everything from the repository root.

## Automated checks

```bash
docker compose up -d db
export INTHEKNOW_TEST_DB="Host=localhost;Username=intheknow;Password=intheknow;Database=postgres"
dotnet restore --locked-mode
dotnet test --no-restore
```

Expected: 0 warnings, 0 failed, and the same tests as before plus the one for a backslash.

**On the system of the image** (FR-006), after the build above:

```bash
docker run --rm --network host -v "$PWD:$PWD" -w "$PWD/backend/InTheKnow.Tests/bin/Debug/net11.0" \
  -e INTHEKNOW_TEST_DB mcr.microsoft.com/dotnet/sdk:11.0 dotnet InTheKnow.Tests.dll
```

These searches must find nothing, and no package may be listed as outdated:

```bash
git grep -nE 'net10\.0|10\.0\.x|\.NET 10|dotnet/(sdk|aspnet):10' -- ':!specs'
dotnet list package --outdated
```

## Upgrade and rollback with the real images

1. Build the old version from the commit before the upgrade and the new one from this branch:
   `docker build -f backend/Dockerfile -t itk-api:old .` and the same with `itk-api:new`.
2. Start the old image on an empty database, with the settings of `deploy/compose.yaml`.
3. Replace it with the new image, on the same database.
4. Put the old image back.

Expected: all three starts answer on port 8080, `dotnet InTheKnow.dll make-admin you@example.com` works on each, and
`pg_dump -s` gives the same structure each time.

## By hand, before the release

| # | Do | Expect | Covers |
|---|---|---|---|
| 1 | Run the check of DEPLOY.md on the server | `x86-64-v2 (supported, searched)`, or an ARM server | US2-3 |
| 2 | Upgrade, then wait for one check of your own calendars | Still signed in; no change messages without a change | US1-1, US1-2 |
| 3 | Sign out and in with an authenticator code | Works | US1-3 |
| 4 | Send a test email from the notifications page | It arrives | US1-4 |
| 5 | Add the processor requirement to the release notes | It is there | FR-010 |
