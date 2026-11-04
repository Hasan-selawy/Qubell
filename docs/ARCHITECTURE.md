# Architecture

Qubell is a multi-tenant restaurant order-pager platform: one app and one database; each restaurant is reached by subdomain.

## Layers

Dependencies run one way: **API → Application → Infrastructure**. Shared is referenced by every backend project.

| Project | Role |
|---|---|
| `Qubell.API` | Controllers, SignalR hub, auth, middleware |
| `Qubell.Application` | Business logic: services, DTOs, validators, mappers |
| `Qubell.Infrastructure` | EF Core, models, repositories, integrations |
| `Qubell.Shared` | Common types, constants, utilities |
| `Qubell.NotificationWorker` | Sends READY alerts from the outbox |
| `Qubell.MaintenanceWorker` | Scheduled cleanups |
| `Qubell.Migrator` | Applies migrations and bootstraps the first admin |

Each of Application and Infrastructure exposes a `Startup.cs` with one extension method (`AddApplicationLayer()`, `AddInfrastructureLayer()`).

## Hosts

| Host | Purpose |
|---|---|
| apex / `www` | Landing page |
| `admin.{root}` | Admin console |
| `{slug}.{root}` | Counter, owner, and guest pages for that restaurant |

Production root domain: `qubell.store`. Staging: `qubell-stg.com`.

## Database (Phase 2)

PostgreSQL 18, EF Core code-first, snake_case via EFCore.NamingConventions.

- **Ids:** uuid v7 for entity tables; `bigint` identity for `order_events`, `push_deliveries`, and `admin_audit_logs`.
- **Tenancy:** restaurant-owned tables carry `restaurant_id` (and `branch_id` where needed). `QubellDbContext` applies global query filters via `ICurrentTenant` (bypass for migrator/admin).
- **Concurrency:** `orders.revision` is the optimistic concurrency token.
- **Numbering:** `branch_counters` holds per-branch `run` / `last_number` / `queue_revision`. Restaurants store `order_numbering_mode` (`AUTO` or `MANUAL`).
- **Roles:** `qubell_owner` (migrations) and `qubell_app` (DML only), created by `deploy/postgres/init.sh` from env passwords.
- **Migrations:** applied only by `Qubell.Migrator` (`InitialCreate`). The running API never migrates.

Schema tables follow `docs/PLAN.md` §4.2. Waiting games need no tables (client-only guest UI).

## Frontend

Next.js in `web/` is UI only. Caddy routes `/api/*` and `/hubs/*` to .NET and everything else to Next. No Route Handlers or Server Actions for data.

## Status

Phase 2 (database): models, configurations, `InitialCreate` migration, Migrator, and Postgres constraint tests. Application services and API land in phase 3. See `docs/PLAN.md`.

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
