# Architecture

Qubell is a multi-tenant restaurant order-pager platform: one app and one database; each restaurant is reached by subdomain.

The product UI uses the Line & Bell system in `web/src/styles/line-bell.css`: Changa for display numerals, Rubik for text, a 3px rule, and a queue rail. The landing page uses shared Qubell teal and navy from `web/src/styles/tokens.css`. Its hero and close are teal, and the Ready interaction takes the hero to the quiet theme surface. Marketing typography and layout live in `web/src/styles/landing.css` and `landing-fonts.css`. Its client islands are `CallHero` (the Ready switch), `Journey` (a sticky stage whose clip changes on IntersectionObserver crossings) and `Footage` (muted inline video, paused under reduced motion, always pausable). The clips in `web/public/media/landing/{ar,en}` are real app footage filmed by `web/scripts/film` against the e2e gateway. Staff headers (`AppHeader`) carry the restaurant mark and colour stripe; restaurant branding is edited through one `BrandingEditor`, by the owner (`/owner/branding`, `/owner/logo`) or the admin (`/admin/restaurants/{id}/branding`, `/logo`). The guest READY alarm lives in `features/guest/lib/readySound.ts` and loops `public/sounds/ready-buzzer.wav`. The open demo stays on `/demo` and is not embedded in the landing page. API contracts, auth, and tenant isolation are unchanged.

The landing hero places decorative order numbers in a clipped grid row above the copy. The numbers can pulse and recede without crossing the headline, description or actions as either language wraps.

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

Next.js App Router in `web/` is UI only (`output: "standalone"`, `images.unoptimized`). Caddy sends `/api/*` and `/hubs/*` to .NET and everything else to Next. There are no Route Handlers or Server Actions for data.

`src/proxy.ts` reads the host and rewrites internally: the apex to the marketing page, `admin.` to `/admin`, and `{slug}.` to `/t/[tenant]`. The browser address never shows `/t/`. The same proxy sets a per-request CSP nonce and the usual security headers.

Server Components render the landing page, the tenant layout's branding, and the guest shell. Signed-in pages are Client Components. They call the API through `openapi-fetch` and the generated `src/shared/api/schema.d.ts` (`pnpm api:types`). Writes send `X-XSRF-TOKEN`; the browser adds `Origin`. The tenant layout loads branding with `node:http` so the restaurant's Host header reaches the API. `fetch` drops that header, and `TenantHostOnly` would answer 404.

The browser connects to `/hubs/orders`. Counters call `JoinBranch`, owners call `JoinRestaurant`, guests call `FollowOrder`, and `Changed` / `QueueChanged` (plus reconnect catch-up) refetch the TanStack Query cache. Polling remains the safety net when the socket is down.

`next-intl` keeps the language out of the URL. Arabic is the default; the choice is the `qubell-locale` cookie. `<html lang dir>` follows it, and layout uses logical Tailwind properties. The interface uses a single light palette, including when the OS requests a different colour scheme.

`public/sw.js` handles only `push` and `notificationclick`. The payload may include `orderId`, `tag`, `orderNumber`, `locale`, `title`, `body`, `icon`, and `badge`. It never includes the guest URL. Subscribing writes `orderId` → token in IndexedDB (`qubell` / `orders`) so a click can focus or open that guest page.

Waiting games (Memory Match, Catch It!) stay on the guest page while the order is preparing. They are client-only and have no tables.

## Status

Phases 1–5 are implemented. Playwright covers guest, counter, owner, and admin in Arabic and English at phone width, against the gateway described in `docs/RUNBOOK.md`. See `docs/PLAN.md`.

## Phase 4 real-time and workers

- **Hub:** `/hubs/orders`. Counters call `JoinBranch` (cookie Branch role) into `branch:{id}`. Owners call `JoinRestaurant` (cookie Owner role) into `restaurant:{id}`. Guests call `FollowOrder(token)` into `order:{id}` and `branch-queue:{branchId}` on the tenant host. Clients receive `Changed(orderId, revision)` and `QueueChanged()` and reload from the API (waiting games stay driven by those live updates).
- **Signals:** `SignalROrderSignals` publishes to the branch, restaurant, order, and branch-queue groups in parallel after each order commit.
- **Outbox:** READY writes the order, event, and outbox row in one transaction; `UnitOfWork` issues `pg_notify('outbox')` before commit. Claim uses `FOR UPDATE SKIP LOCKED`. Dispatch re-checks READY + revision, sends Web Push, records `push_deliveries`, deletes 404/410 subscriptions, retries 5s/15s/45s up to 5 attempts, and expires after 10 minutes.
- **Workers:** NotificationWorker listens for notify (2s poll fallback) and runs `IOutboxDispatchService`. MaintenanceWorker runs hourly cleanup for old deliveries, expired subscriptions/guest links/sessions, old throttles, and processed outbox rows.
- **Push payload:** title = restaurant name; body from `PushTexts` resx; icon = public logo URL when present; badge = `/icons/badge-96.png`; tag = order id. Endpoints are never logged.

## Phase 3 foundation

API uses versioned controllers and common result envelopes. Application registers infrastructure and FluentValidation. UnitOfWork owns commits; repositories never save. HTTP tenant adapters replace the migrator default. Signals remain no-op until Phase 4. Run the API with ConnectionStrings__Qubell and App__RootDomain; API never migrates. Microsoft.AspNetCore and EF Core packages are pinned at 10.0.16.

## Phase 3 accounts

Cookie contains only a session id; each request revalidates account and tenant membership. Login failures use serialized, hashed identifier/IP throttle rows. Admin authentication uses email and password on the admin host; authenticator enrollment is not required (updated 2026-11-09). GET /auth/me issues XSRF-TOKEN; all writes require Origin and X-XSRF-TOKEN. Account password resets revoke all sessions atomically. Request URLs and EF exception details are excluded from API logs.

## Phase 3 restaurants and branches

Admin provisions tenants and branch accounts, archives/restores, and changes numbering mode in one PUT /admin/restaurants/{id}/numbering-mode. Owners manage branding, normalized PNG logos, review and social URLs and branch passwords. Owner and branch passwords need at least 8 characters with the four character classes; generated passwords stay 12 characters. Identity still requires 12 characters for the platform administrator bootstrap. Logos are accepted as JSON base64 (2 MiB max), decoded only as PNG/JPEG, stripped of metadata, and fitted to 512x512. Public logos return image bytes. Slugs remain permanent. Branch archival locks the branch, checks active/undoable orders, and revokes sessions; restore never restores old sessions.

## Phase 3 orders

Order writes lock branch then branch_counters until commit. AUTO skips reserved numbers; MANUAL requires a positive unreserved receipt. Every transition takes expectedRevision. Undo collect expires exactly at 30 seconds (`OrderPolicy.CollectionUndoWindow`, matching `DemoService` and frontend `UNDO_COLLECT_SECONDS`). READY saves event and outbox atomically; NotificationWorker dispatches Web Push. Idempotent retries consume no number and issue a fresh hashed guest link, except cancelled orders. QR GET issues a fresh 24-hour link because plaintext tokens are never stored. Reset requires expectedRun and no active/undoable orders. Lists are bounded to 100 rows. Repositories return scoped entities/read rows mapped by Application, preserving the dependency direction rather than referencing Application DTOs from Infrastructure.

## Phase 3 guests and push subscriptions

Guest links are 32 random bytes encoded as 64 lowercase hex characters, hashed with SHA-256, and expire after 24 hours. Guest reads reveal review and social URLs only after collection. Subscriptions use known push provider HTTPS hosts and validated key sizes. Branch/counter locks serialize subscriptions with order transitions. Five endpoints maximum per order; an existing endpoint updates in place. Collection/cancellation deletes subscriptions; cancellation revokes guest links. Delivery is handled in Phase 4.

## Phase 3 reports

Owner reports and CSV share a service and one tenant-scoped PostgreSQL query. The query returns overall and per-branch metrics for two periods, plus daily and hourly volume for the current period. Date boundaries follow the restaurant’s IANA time zone and handle daylight-saving gaps and overlaps. Preparation and pickup samples retain the pager.Net creation-cohort and event-window rules.

## Phase 3 contract and authentication hardening

- `openapi/v1.json` is generated by the API build, with explicit response schemas. Build-time document generation uses ephemeral Data Protection and does not connect to a database.
- Runtime keys persist in Postgres. Supply `DataProtection__CertificateBase64` (PKCS#12) and `DataProtection__CertificatePassword`; a certificate is mandatory outside Development/Testing. Retain it across releases.
- First-admin bootstrap needs only `Admin__Email` and `Admin__Password`. Authenticator keys and enrollment are no longer used (updated 2026-11-09). No email service or enrollment API is introduced.
- Login accepts admin bootstrap email and either short or tenant-prefixed branch login. Password reset/disable and login lock the user row so sessions cannot slip past revocation during reset.
- API tests use WebApplicationFactory, cloned Postgres 18 databases, and Respawn before seeding. Cookie replay tests cover every protected endpoint; role/tenant checks remain in services too.
- Tenant hosts are resolved directly on each request, without the proposed 60-second cache, so archive/restore takes effect immediately. This deliberately avoids cache invalidation state in Phase 3.
- Standard JSON responses use the common envelope; logo image and CSV downloads use their native media types. QR responses carry PNG bytes as JSON base64 and a fresh guest URL.

IdentitySetup registers Data Protection for standalone consumers as well as API. The admin bootstrap integration test exercises this real service graph and verifies idempotent email/password admin creation and sign-in. Active queue responses include numbering run and queue revision even when no active order remains.

Phase 3 verification (2026-11-04): exact CI restore, warning-as-error build, format verification, 26 unit tests, 25 Postgres integration tests, and 3 architecture tests all pass. OpenAPI exports 42 operations. No schema migration or package-version change was required. Phase 4 delivery remains deferred. See `docs/PHASE3-SUMMARY.md` for output tails and implementation notes.

## Browser push and branch receipt entry (2026-11-05)

GuestResponse supplies only the API's configured public VAPID key. Follow requests permission synchronously, unlocks audio, registers /sw.js at root scope, replaces subscriptions using an obsolete applicationServerKey, and persists endpoint/keys. READY commits the outbox item with the order. NotificationWorker leases it, reads scoped targets, sends encrypted Web Push, and records outcomes independently of guest tabs. The worker displays notifications without any window; IndexedDB maps order IDs to guest bearers for clicks.

`web/src/features/guest/lib/readySound.ts` starts the confirmation buzz and the separate keep-awake audio element in the same Follow gesture. The second element loops `/sounds/keep-awake.wav` with `loop = true` and audio unmuted. `useGuestOrder.ts` sets `refetchIntervalInBackground: true` so polling can detect READY in a hidden tab. `useFollowAlerts.ts` releases audio when Follow stops, the order becomes terminal, or the page unmounts.

Tenant /b/{branchId} is fixed branch receipt entry. BranchGuestService normalizes ASCII, Arabic-Indic and Persian digits, serializes against numbering changes, resolves only current-run PREPARING/READY orders, and issues a fresh hashed 24-hour bearer. Durable IP/branch buckets count lookup attempts. No guest branch picker. Authorized owner/admin QR endpoints use IQrRenderer and PublicOrigin including PublicHttpsPort. Owner branch rows and admin restaurant/branch rows open a bilingual printable poster with PNG download. Admin restaurant rows use an authoritative branch list.

Workers register AddWorkerLayer, containing background dependencies only, avoiding HTTP identity/cookie dependencies during Development startup validation.

## Public demo

The root-host `/demo?start=1` page starts an anonymous counter only after client navigation using an antiforgery-protected POST. Marketing links neither mint tokens nor create sessions. `/api/v1/demo` uses DemoService, an HttpOnly host-only Strict capability cookie, SHA-256 hashes and HMAC-derived per-order guest bearers. DemoRepository accesses only demo_sessions, demo_orders and demo_budgets; there are no production entity foreign keys, outbox writes, push subscriptions or SignalR groups. Row locks serialize each counter and atomic hourly budgets bound starts, reads and writes. Ending deletes the session with cascading orders; expiry rejects both counter and guest capabilities.

The demo board reuses NewOrderDialog, OrderCard and QrDialog. A separate small phone bezel embeds the real GuestOrderPage at `/demo/o/{token}`. It polls the demo projection every three seconds, supports sound-only Follow, and never calls push APIs. CSP permits same-origin frames only on demo guest URLs. Guest URLs use AppOptions.PublicOrigin, including the configured local HTTPS port.

## Admin password sign-in (2026-11-09)

Admin login and per-request session validation no longer depend on Identity two-factor flags or an authenticator key. The client submits email/password directly to /auth/login and opens the dashboard. The unused /auth/2fa/verify route, request validator and UI step were removed. LoginResponse retains RequiresTwoFactor=false for client compatibility. Password hashes, 8-hour admin sessions, hashed identifier/IP throttles, lockout, CSRF, host/role checks and revocation remain enforced. Existing Identity two-factor fields may remain stored but are ignored; no schema change is needed.


## Queue position and local verification - 2026-11-09

Guest responses now expose nullable ordersAhead, counted by earlier queue sequence among PREPARING orders in the same restaurant and branch. Demo counts use only its isolated session. Waiting clients poll every three seconds because a predecessor can change without changing the guest order revision; existing SignalR continues to update its own status. No schema or package changes.

## Temporary Render hosting

Until Oracle Always Free is wired, production preview can run on Render via `docker/render.Dockerfile`: Caddy terminates the public port and proxies `/api/*`, `/hubs/*`, and `/health` to the API and all other paths to Next.js. `App__RootDomain` / `ROOT_DOMAIN` are `qubell.onrender.com`. This is a stopgap; the target remains Cloudflare + Oracle from `docs/PLAN.md` �13.


## Render startup correction (2026-11-24)

The all-in-one preview container runs migrations, API, Next standalone, both workers and Caddy. Caddy owns the public port; the API uses loopback 8081 and Next uses 3000 with a wildcard bind to preserve Next's internal rewrite routing. Startup checks actual API/database and frontend readiness. Bash supervises every child and stops the entire container on any child exit. There is no schema-reset path and no placeholder HTTP 200 health server. The runtime includes Node's required libatomic library and validates Node during image build.


### Render port discovery

Caddy must bind the public PORT before Next starts. Render otherwise detects Next on 3000 and directs public traffic to the wrong process. Caddy returns HTTP 503 until the entrypoint creates /tmp/qubell-ready after API/database and frontend checks pass; subsequent health requests reach the real API. The file is removed on every start and shutdown, including reused-container restarts.

## Automatic receipt number matching

The cashier board reads `numbering.nextNumber` from the active queue. The value is derived from the branch counter's last number and is null at integer exhaustion. The branch-only `POST /api/v1/counter/runs/next-number` locks the same counter as order creation, checks the current run, and records the change in the existing audit log in the same transaction.

## Branch QR automatic claim

The permanent branch QR opens `/b/{branchId}`. On load the page makes one CSRF-protected `POST /api/v1/guest/branches/{id}/latest`. The API reuses the branch and IP budgets for receipt lookup and locks the scoped branch counter before selecting a candidate. Only an unclaimed Preparing order from the current run and the last three minutes qualifies. Creation time and queue sequence determine which order is newest. The claim timestamp and a fresh 24-hour guest link are saved in one transaction.

Manual branch receipt lookup records the first claim timestamp too. It can still return current-run Preparing or Ready orders that another guest already looked up. The claim marker does not change the order's status or revision. A successful automatic claim adds `from` to the guest page URL so the guest can open `/b/{branchId}?manual=1` and type the receipt number.

## Guest waiting world

Public branding supplies the logo URL and both colours. The legacy kitchen setting stays in the contract for compatibility. All restaurants share the receipt and live rail.

The guest page (`GuestOrderPage`) has two pieces in `web/src/features/guest/components/`:

- `TicketRail` places the guest's ticket and up to four ahead tickets by slot from the bell (`--slot`). Ahead tickets are keyed by distance from the guest's ticket, so the one nearest the bell leaves and the rest slide. A short-lived ghost lifts off at the bell on each decrease. An unknown count hides the rail.
- `BrandSplash` covers the first open of each order token in a tab (sessionStorage), and the branch QR claim. It shows for at least 1.4 seconds, leaves when the order loads, and never stays past 3 seconds. The guest page continues the branch page's splash when the URL has `from`. The demo has no splash.

The guest page follows the receipt-printer design. The neutral theme surface dominates the receipt and page. The restaurant's primary colour fills the printer body and Follow button. Its secondary colour fills the printer lip, active ticket clip, games button and optional review link. The live ticket rail fits the available width. Ready centres the guest's rail ticket and stamps the receipt stub. Collected shows a separate stamped slip and the optional review ticket. The rail appears only while an order is live, so Collected and Cancelled use a compact printer with the brand row and lip. The receipt reaches up into the printer's mouth as one sheet. The page ground, shadows and stamp ink are derived from the primary colour in `guest.css`, with the ink's lightness capped so any brand colour stays readable on paper. Review and social links are two matching tickets. Reduced motion stops rail and splash animations. The landing hero and guest journey use Arabic and English recordings of the same page. Two stills at the end of the journey show sample restaurant branding.

The public FAQ renders `landing.faqs` from the active locale. The Arabic and English lists contain nine question-and-answer pairs in the same order and use a shared accordion.

## Staff navigation and branch links

The public form only offers restaurant sign-in. The hosted platform team signs in at `/admin/login`. Login pages verify an existing session in the selected workspace before routing to the matching dashboard. The last restaurant code on a shared host is an optional routing hint. Only the API establishes identity and membership. A successful sign-out clears the query cache and returns to the marketing homepage.

Owners manage independent review and social URLs per branch. Both links require HTTPS without embedded credentials. The guest API only returns the links for collected orders. The same branch and tenant checks cover both settings. The optional `socialUrl` request member preserves its previous value when omitted and clears it when sent as an empty string.

## Single-address workspaces

In single-address mode the configured root host serves marketing at `/`, staff sign-in at `/login`, the platform admin at `/admin`, and restaurant pages at `/r/{slug}`. The proxy rewrites restaurant pages to the existing internal routes. API and SignalR requests carry the same workspace prefix. ASP.NET resolves and strips that prefix before routing and still validates restaurant membership and account roles against the session. A cookie presented in the wrong workspace cannot authorize a request and remains usable in its own workspace.

Render's Caddy ingress matches the full restaurant API and SignalR path prefixes, so nested endpoints reach ASP.NET with their original paths. Restaurant UI routes still go through Next.

The public demo stays at `/demo`. Receipt links, printed branch QR links, public logos, report exports, and notification navigation use the restaurant's path on the same host. A guest bearer still belongs to its original restaurant. The legacy host configuration is available for rollback.
