# Runbook

Operational notes for local development and deploys. Expand as environments come online (phase 6+).

## Local build

```bash
dotnet build Qubell.slnx
```

Requires the SDK version in `global.json` (`10.0.402`, `rollForward: latestPatch`).

## Database (Phase 2)

### Roles

`deploy/postgres/init.sql` creates:

| Role | Purpose |
|---|---|
| `qubell_owner` | Runs migrations (DDL) |
| `qubell_app` | App/workers DML only |

Default local passwords in that script are placeholders; replace before any shared environment.

### Apply migrations

```bash
# Connection string for the owner role
set ConnectionStrings__QubellMigrations=Host=localhost;Database=qubell;Username=qubell_owner;Password=...

dotnet run --project src/Tools/Qubell.Migrator
```

Optional first-admin bootstrap (Migrator only):

```bash
set Admin__Email=...
set Admin__Password=...
```

Remove those secrets after the first admin exists.

### Add a migration

```bash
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

1. Start Postgres (see `deploy/docker-compose.yml`) so `init.sql` creates roles.
2. Run `Qubell.Migrator`.
3. Run `Qubell.API` and the workers with the `qubell_app` connection string.
4. Run the Next.js app in `web/`.

## Deploy

Staging and production deploy via GitHub Actions (`deploy.yml`) to Oracle Always Free ARM servers behind Cloudflare. Details in `docs/PLAN.md` sections 13–15. Migrator runs once per deploy before API/workers start.

## Backups and rollback

Documented in the plan; scripts live under `deploy/scripts/` once added.
