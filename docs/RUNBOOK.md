# Runbook

Operational notes for local development and deploys. Expand as environments come online (phase 6+).

## Local build

```bash
dotnet build Qubell.slnx
```

Requires the SDK version in `global.json` (`10.0.402`, `rollForward: latestPatch`).

## Local run

Not wired yet. After later phases:

1. Start Postgres (see `deploy/docker-compose.yml`).
2. Run `Qubell.Migrator`.
3. Run `Qubell.API` and the workers.
4. Run the Next.js app in `web/`.

## Deploy

Staging and production deploy via GitHub Actions (`deploy.yml`) to Oracle Always Free ARM servers behind Cloudflare. Details in `docs/PLAN.md` sections 13–15.

## Backups and rollback

Documented in the plan; scripts live under `deploy/scripts/` once added.
