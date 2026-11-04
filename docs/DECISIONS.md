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

**Decision:** Order numbering is a **per-restaurant setting**. **Auto is the default**; manual receipt-number entry is the per-restaurant opt-in. Admin can switch with one click.

**Context:** Section 1 recommended dropping automatic order numbering for v1; that recommendation is superseded. Product direction: automatic numbering is the norm.

**Consequence:**

- `restaurants.order_numbering_mode` stores `AUTO` or `MANUAL` (CHECK-constrained text); column and CLR default are `AUTO`.
- Auto: numbers come from `branch_counters` per branch; reset rules still apply (`run` / `last_number`).
- Manual: counter enters the receipt number; uniqueness among active (`PREPARING`/`READY`) orders per branch is enforced by `ux_orders_branch_active_number`. Historical uniqueness within a run remains `ux_orders_branch_run_number`.
- Admin one-click switch and counter create flow land in phase 3.

## 2026-11-04 — Phase 2 database

**Decision:** Ship the full §4 schema in one named migration (`InitialCreate`), using `IdentityUserContext` (no roles table), Restrict FKs by default, and Cascade only for logo / guest links / push subscriptions.

**Context:** Phase 2 done-when is migration on Postgres 18 plus green constraint tests.

**Consequence:**

- Constraint tests use Testcontainers `postgres:18.6-alpine` (section 11 image).
- `Qubell.Migrator` applies migrations then optionally bootstraps the first admin from `Admin__Email` / `Admin__Password` under a Postgres advisory lock.
- `deploy/postgres/init.sh` creates `qubell_owner` and `qubell_app` using `QUBELL_OWNER_PASSWORD` / `QUBELL_APP_PASSWORD` (fails if unset). No passwords in repo files.
- No packages beyond section 11 were added. TestSupport avoids `xunit.v3` so it need not be an executable test project; IntegrationTests wrap the fixture for assembly lifetime.

## 2026-11-04 — GuestLink and PushDelivery tenant scope

**Decision:** Apply global query filters on `GuestLink` and `PushDelivery` through their parent navigations (`Order` and `NotificationOutboxItem`), which already carry `restaurant_id`.

**Context:** §4.2 does not give these tables their own `restaurant_id`. Without a filter, a careless query could read another tenant's rows by id.

**Consequence:** Filters use `e.Order.RestaurantId` / `e.Outbox.RestaurantId` (EF joins the parent). Guest token lookups in phase 3 still must resolve the host restaurant first and bypass or scope accordingly. Direct raw SQL bypasses filters and must stay restaurant-scoped in repositories.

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
