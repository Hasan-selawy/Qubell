# Phase 3 implementation summary

Completed 2026-11-04 on `phase-3-api`. All six exact CI commands exited 0. No push, merge, production access, migration, package-version change, or spending.

## Features

- Accounts: secure host-only cookies, per-request revocable session validation, membership checks, generic failures, serialized identifier/IP throttle, Identity lockout and admin TOTP; owner create/list/reset/disable and audit. Reset/login serialize on the user row. Bootstrap email login works.
- Restaurants/branches: admin provisioning/update/archive/restore, one-call AUTO/MANUAL toggle, owner branding/logo/review URL/password reset, public branding/logo. Archive blocks active/undoable orders and revokes sessions.
- Orders: UUID idempotency, branch/counter row locks, reserved-number skipping/rejection, paged lists, five revision-checked transitions, 180-second undo, atomic events/READY outbox, QR slips and numbering reset. Active responses include run/queue revision when empty.
- Guest: random 32-byte tokens, SHA-256 only stored, 24-hour expiry, cancellation revocation, tenant scoping, review URL only after collection. Push validation, five-device cap, endpoint upsert, scoped deletion, transition cleanup.
- Reports: restaurant local-calendar periods, daylight-saving boundaries, one SQL aggregate for branch counts and preparation/pickup medians/averages, formula-guarded CSV.
- Foundation: result envelopes, repositories/UoW, versioning, CSRF/same-origin guards, security headers, HTTP adapters, no-op signals, health, Mapperly, safe logging and generated OpenAPI (42 operations).

## Deviations and setup

- Tenant lookup runs per request instead of using the proposed 60-second cache, giving archive/restore immediate effect.
- Infrastructure returns scoped entities/read rows, mapped in Application, preserving the required dependency direction instead of referencing Application DTOs.
- Logo uploads use JSON base64 and normalize PNG/JPEG into metadata-free 512x512 PNG. Logo and CSV downloads use native media types. QR GET/idempotent retries issue fresh links because plaintext tokens are never stored; cancelled retries issue none.
- TOTP enrollment uses the optional operator secret `Admin__AuthenticatorKey` during first-admin bootstrap. No public enrollment endpoint or email was added. Runtime Data Protection certificates are mandatory outside Development/Testing.
- Existing SDK `10.0.402` was retained from the starting branch; plan lists `10.0.403`. Added package references use existing central versions only.
- Existing `docs/PLAN.md` was executed inline; there was no `.planning` scaffold. TypeScript/frontend work, SignalR delivery and workers remain later phases.

## Verification

26 unit, 25 PostgreSQL 18 integration, and 3 architecture tests pass. Tests include WebApplicationFactory, Respawn, all endpoint operations through journeys/access checks, cookie replay across tenants, parallel creates/idempotency, concurrent stale revisions, exact undo boundary, guest expiry/revocation, push limits, CSV injection, and TOTP/bootstrap.

The final bootstrap test found missing Data Protection registration in standalone Identity setup. Fixed in IdentitySetup; the complete CI sequence was rerun afterward.

### Restore

`dotnet restore Qubell.slnx`

```text
Determining projects to restore...
  All projects are up-to-date for restore.
```

### Build

`dotnet build Qubell.slnx --no-restore -warnaserror`

```text
Build succeeded.
    0 Warning(s)
    0 Error(s)

Time Elapsed 00:00:07.06
```

### Format

`dotnet format Qubell.slnx --verify-no-changes --no-restore`

```text
(no output; exit 0)
```

### Unit

`dotnet test tests/Qubell.UnitTests/Qubell.UnitTests.csproj --no-build --verbosity normal`

```text
C:\Dev\Personal\qubell\tests\Qubell.UnitTests\bin\Debug\net10.0\Qubell.UnitTests.dll (net10.0|x64) passed (1s 243ms)

Test run summary: Passed!
  total: 26
  failed: 0
  succeeded: 26
  skipped: 0
  duration: 1s 531ms
```

### Integration

`dotnet test tests/Qubell.IntegrationTests/Qubell.IntegrationTests.csproj --no-build --verbosity normal`

```text
C:\Dev\Personal\qubell\tests\Qubell.IntegrationTests\bin\Debug\net10.0\Qubell.IntegrationTests.dll (net10.0|x64) passed (22s 811ms)

Test run summary: Passed!
  total: 25
  failed: 0
  succeeded: 25
  skipped: 0
  duration: 23s 124ms
```

### Architecture

`dotnet test tests/Qubell.ArchitectureTests/Qubell.ArchitectureTests.csproj --no-build --verbosity normal`

```text
C:\Dev\Personal\qubell\tests\Qubell.ArchitectureTests\bin\Debug\net10.0\Qubell.ArchitectureTests.dll (net10.0|x64) passed (2s 972ms)

Test run summary: Passed!
  total: 3
  failed: 0
  succeeded: 3
  skipped: 0
  duration: 5s 551ms
```

## Implementation commits

```text
83f3772f45e996caadd480acec1868dd2dbe96b8 feat(api): add Phase 3 service and API foundation
3a42effa75cc0854f378eaea7799131eca16e785 feat(auth): add tenant-scoped cookie sessions and owner administration
906ae7d0df7d6ba621c3d4b63460ed4ad88a0a82 feat(tenants): add restaurant and branch management
14931aac621985593094a061ce5fcdf3ed4d39e7 feat(orders): add locked numbering and revision-checked lifecycle
89f6131cee1e34c17e3aa957233fe92eb29e566c feat(guest): add scoped tracking and push subscriptions
df84f1282adb91aa23a9143dfaab08fbdd3726ac feat(reports): add local-calendar aggregates and guarded CSV export
7b77e3385fc052ffb94c915977454a04376f2d7a feat(api): publish contract and complete Phase 3 verification coverage
```

Documentation close-out commits follow these implementation commits.
