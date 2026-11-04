# Decisions

Record product and technical choices here as they are made. See `docs/PLAN.md` for the planned stack and structure.

## 2026-11-04 — Phase 1 skeleton

- Repo layout, solution, central package versions, and agent rules follow `docs/PLAN.md` sections 2, 3.1, 11, and 16.
- No business logic yet; projects are empty shells that build.
- `global.json` also sets `"test": { "runner": "Microsoft.Testing.Platform" }` so `dotnet test` works with xunit.v3 on the .NET 10 SDK (required; not shown in the plan's `global.json` snippet).
- Worker projects use `FrameworkReference` to `Microsoft.AspNetCore.App` instead of a `Microsoft.Extensions.Hosting` PackageReference (that package is not in section 11).
- CI is backend-only for now; frontend and OpenAPI contract jobs wait until `web/` and the API contract exist.
- Test projects live under `tests/` (section 3.2) so the empty solution and CI can build/run placeholders; section 3.1 listed only the product projects.

## 2026-11-04 — Waiting games

**Decision:** Keep waiting games.

**Context:** Section 1 listed waiting games under "To decide."

**Consequence:** Guest experience retains waiting games. In pager.Net they are pure client-side JS (Memory Match, Catch It!) with no database tables. Phase 2 adds no game schema; guest UI mounts them in phase 5.

## 2026-11-04 — Order numbering mode

**Decision:** Order numbering is a **per-restaurant setting**. Admin chooses **Auto** or **Manual receipt entry** and can switch with one click.

**Context:** Section 1 recommended dropping automatic order numbering for v1; that recommendation is superseded.

**Consequence:**

- `restaurants.order_numbering_mode` stores `AUTO` or `MANUAL` (CHECK-constrained text).
- Auto: numbers come from `branch_counters` per branch; reset rules still apply (`run` / `last_number`).
- Manual: counter enters the receipt number; uniqueness among active (`PREPARING`/`READY`) orders per branch is enforced by `ux_orders_branch_active_number`. Historical uniqueness within a run remains `ux_orders_branch_run_number`.
- Admin one-click switch and counter create flow land in phase 3.

## 2026-11-04 — Phase 2 database

**Decision:** Ship the full §4 schema in one named migration (`InitialCreate`), using `IdentityUserContext` (no roles table), Restrict FKs by default, and Cascade only for logo / guest links / push subscriptions.

**Context:** Phase 2 done-when is migration on Postgres 18 plus green constraint tests.

**Consequence:**

- Constraint tests use Testcontainers `postgres:18.6-alpine` (section 11 image).
- `Qubell.Migrator` applies migrations then optionally bootstraps the first admin from `Admin__Email` / `Admin__Password` under a Postgres advisory lock.
- `deploy/postgres/init.sql` creates `qubell_owner` and `qubell_app`.
- No packages beyond section 11 were added. TestSupport avoids `xunit.v3` so it need not be an executable test project; IntegrationTests wrap the fixture for assembly lifetime.
