# Runbook

Operational notes for local development and deploys. Expand as environments come online (phase 6+).

## Local build

```bash
dotnet build Qubell.slnx
```

Requires the SDK version in `global.json` (`10.0.402`, `rollForward: latestPatch`).

## Secrets and environment

Names (no values) live in `deploy/.env.example`. Never commit real passwords.

| Variable | Used by | Purpose |
|---|---|---|
| `POSTGRES_PASSWORD` | Postgres image | Superuser on first start |
| `QUBELL_OWNER_PASSWORD` | `deploy/postgres/init.sh` | `qubell_owner` login (required; script exits if unset) |
| `QUBELL_APP_PASSWORD` | `deploy/postgres/init.sh` | `qubell_app` login (required; script exits if unset) |
| `ConnectionStrings__Qubell` | API, workers | App DML connection (`qubell_app`) |
| `ConnectionStrings__QubellMigrations` | Migrator (required), design-time EF | Owner connection (`qubell_owner`); Migrator does not fall back to the app connection string |
| `Admin__Email` / `Admin__Password` | Migrator only | First admin bootstrap; remove after use |

Local alternatives: user-secrets on the Migrator project, or exporting the vars in your shell. `appsettings.json` does not store passwords.

Design-time (`dotnet ef`): set `ConnectionStrings__QubellMigrations`. If unset, the factory falls back to a clearly marked local-dev placeholder string.

## Database (Phase 2)

### Roles

`deploy/postgres/init.sh` (mounted into the Postgres init directory) creates:

| Role | Purpose |
|---|---|
| `qubell_owner` | Runs migrations (DDL) |
| `qubell_app` | App/workers DML only |

### Apply migrations

```bash
# Connection string for the owner role (env or user-secrets)
export ConnectionStrings__QubellMigrations='Host=localhost;Database=qubell;Username=qubell_owner;Password=...'

dotnet run --project src/Tools/Qubell.Migrator
```

Optional first-admin bootstrap (Migrator only):

```bash
export Admin__Email=...
export Admin__Password=...
```

Remove those secrets after the first admin exists.

### Add a migration

```bash
export ConnectionStrings__QubellMigrations='Host=localhost;Database=qubell;Username=qubell_owner;Password=...'

dotnet ef migrations add <Name> \
  --project src/Qubell.Infrastructure \
  --startup-project src/Tools/Qubell.Migrator \
  --output-dir Migrations \
  --context QubellDbContext
```

Review the SQL (`dotnet ef migrations script`) before merging. Never edit an applied migration.

### Constraint tests

```bash
dotnet test tests/Qubell.IntegrationTests
```

Needs Docker. Tests start `postgres:18.6-alpine` via Testcontainers, migrate a template database, and clone it per class.

## Local run

Not fully wired yet. After later phases:

1. Start Postgres (see `deploy/docker-compose.yml`) so `init.sh` creates roles from `QUBELL_*_PASSWORD`.
2. Run `Qubell.Migrator` with `ConnectionStrings__QubellMigrations`.
3. Run `Qubell.API` and the workers with `ConnectionStrings__Qubell` (`qubell_app`).
4. Run the Next.js app in `web/`.

## Deploy

Staging and production deploy via GitHub Actions (`deploy.yml`) to Oracle Always Free ARM servers behind Cloudflare. Details in `docs/PLAN.md` sections 13–15. Migrator runs once per deploy before API/workers start.

## Backups and rollback

Documented in the plan; scripts live under `deploy/scripts/` once added.

## Phase 3 foundation

API uses versioned controllers and common result envelopes. Application registers infrastructure and FluentValidation. UnitOfWork owns commits; repositories never save. HTTP tenant adapters replace the migrator default. Signals remain no-op until Phase 4. Run the API with ConnectionStrings__Qubell and App__RootDomain; API never migrates.

## Phase 3 accounts

Cookie contains only a session id; each request revalidates account and tenant membership. Login failures use serialized, hashed identifier/IP throttle rows. Admin authentication requires existing Identity TOTP enrollment; unenrolled admins fail closed. GET /auth/me issues XSRF-TOKEN; all writes require Origin and X-XSRF-TOKEN. Account password resets revoke all sessions atomically. Request URLs and EF exception details are excluded from API logs.

## Phase 3 restaurants and branches

Admin provisions tenants and branch accounts, archives/restores, and changes numbering mode in one PUT /admin/restaurants/{id}/numbering-mode. Owners manage branding, normalized PNG logos, review URLs and branch passwords. Logos are accepted as JSON base64 (2 MiB max), decoded only as PNG/JPEG, stripped of metadata, and fitted to 512x512. Public logos return image bytes. Slugs remain permanent. Branch archival locks the branch, checks active/undoable orders, and revokes sessions; restore never restores old sessions.

## Phase 3 orders

Order writes lock branch then branch_counters until commit. AUTO skips reserved numbers; MANUAL requires a positive unreserved receipt. Every transition takes expectedRevision. Undo collect expires exactly at 180 seconds. READY saves event and outbox atomically; Phase 4 dispatch is deferred. Idempotent retries consume no number and issue a fresh hashed guest link, except cancelled orders. QR GET issues a fresh 24-hour link because plaintext tokens are never stored. Reset requires expectedRun and no active/undoable orders. Lists are bounded to 100 rows. Repositories return scoped entities/read rows mapped by Application, preserving the dependency direction rather than referencing Application DTOs from Infrastructure.

## Phase 3 guests and push subscriptions

Guest links are 32 random bytes encoded as 64 lowercase hex characters, hashed with SHA-256, and expire after 24 hours. Guest reads reveal review URLs only after collection. Subscriptions use known push provider HTTPS hosts and validated key sizes. Branch/counter locks serialize subscriptions with order transitions. Five endpoints maximum per order; an existing endpoint updates in place. Collection/cancellation deletes subscriptions; cancellation revokes guest links. Delivery remains Phase 4.

## Phase 3 reports

Owner reports use Today, Last7Days or Last30Days in the restaurant IANA time zone. Calendar boundaries handle daylight-saving gaps/overlaps. One parameterized PostgreSQL aggregate computes per-branch counts, preparation median/average, and pickup wait median/average. Report cohorts use order creation time, with duration samples limited to the selected window as in pager.Net. CSV quotes fields, uses invariant numbers, and prefixes formula-leading cells. Optional branchId is checked against the current tenant. Reports and CSV share the same service authorization and validation.
