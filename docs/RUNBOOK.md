# Runbook

Operational notes for local development and deploys. Expand as environments come online (phase 6+).

The product UI uses Line & Bell (`web/src/styles/line-bell.css`, self-hosted Changa and Rubik); the landing page uses "The Call" (`web/src/styles/landing.css`, self-hosted Alexandria). Open the landing at `/` and the live cashier-plus-phone demo at `/demo?start=1`. A running Next dev server picks up the styles on refresh; restart it only if font files were added while the server was already serving `public/fonts`. On the landing, press the Ready button in the yellow hero: the shouted numbers drop to a whisper and the phone plays the Ready flood; "Bring back the rush" resets it. Scroll through "One order, from receipt to pickup": the sticky clip changes at each of the four stations. With the OS "reduce motion" setting on, nothing animates and clips wait for their play button.

## Local build

```bash
dotnet build Qubell.slnx
```

Requires the SDK version in `global.json` (`10.0.402`, `rollForward: latestPatch`). Microsoft.AspNetCore and EF Core packages are pinned at 10.0.16 in `Directory.Packages.props`. If `dotnet restore Qubell.slnx` fails with NU1902 or NU1903, bump those pins to the patched 10.0.x release rather than disabling audit.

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

1. Start Postgres (see `deploy/docker-compose.yml`) so `init.sh` creates roles from `QUBELL_*_PASSWORD`.
2. Run `Qubell.Migrator` with `ConnectionStrings__QubellMigrations`.
3. Run `Qubell.API` and the workers with `ConnectionStrings__Qubell` (`qubell_app`).
4. Run the Next.js app as in the frontend section below. Point it at the API with `API_INTERNAL_URL` and the same `ROOT_DOMAIN` the API uses (`App__RootDomain`).

## Frontend

Requires Node 26 (`engines` is `26.x`) and pnpm 12.16.1 (`packageManager` in `web/package.json`). From a machine that still has an older Node, install Node 26.13.0 and enable that pnpm with Corepack.

```bash
cd web
corepack enable
corepack prepare pnpm@12.16.1 --activate
pnpm install --frozen-lockfile
pnpm api:types   # regenerates src/shared/api/schema.d.ts from ../openapi/v1.json
pnpm dev
```

| Variable | Purpose |
|---|---|
| `ROOT_DOMAIN` | Apex the proxy treats as marketing. Default `qubell.store`. Local and Playwright use `qubell.localhost`. |
| `API_INTERNAL_URL` | Where the server-side branding fetch connects. Default `http://api:8080`. The request's Host header is `{slug}.{ROOT_DOMAIN}`. |
| `WebPush__PublicKey` | VAPID public key the guest page passes to `pushManager.subscribe`. Same value as the API. Never put the private key in `web/`. |

`pnpm dev` is the local UI. Production shape is `pnpm build` then the standalone server (`node .next/standalone/server.js`) with `HOSTNAME=0.0.0.0`. Caddy still owns `/api` and `/hubs`.

Language is the `qubell-locale` cookie (`ar` or `en`), not a URL prefix. `/?lang=en` on the marketing host sets the cookie and redirects back to a clean URL. All pages use the light palette. Old theme cookies are ignored.

### Playwright

Journeys live in `web/e2e`. They do not boot Postgres or the API. `e2e/support/gateway.mjs` listens on `127.0.0.1:4300`, answers `/api/v1` and `/hubs/orders`, and proxies everything else to the standalone app on port 3100 with the caller's Host intact. `e2e/support/start-web.mjs` serves the production build the way the web container will. `pnpm build` has to run first.

```bash
cd web
pnpm build
pnpm e2e
```

The matrix is Arabic/English on the light palette, Chromium at 390×844, with axe on the pages the journeys stop on. Each test creates a tenant through `POST /__test/tenants` on the gateway (that path is not part of the product API). Node on Windows does not resolve `*.qubell.localhost`, so anything the test process fetches itself uses `127.0.0.1`. The browser does resolve those names, which is what the product's host routing needs. The gateway's control routes are how a test marks an order ready, bumps a revision, or reads stored push subscriptions without a guest URL in the payload.

## Deploy

### Render (temporary)

Build `docker/render.Dockerfile` from the private `Hasan-selawy/Qubell` repository. The Render GitHub app must have repository access. Do not use expiring image registries. Service: `qubell` (`srv-dbfnaoqjnfac73d0jcsg`).

- Runtime: Docker; Dockerfile: `./docker/render.Dockerfile`; context: `.`; no start-command override. Health check: `/health`.
- Database: `qubell-db-2` (`dpg-dc5jia6i0phs73e0a1cg-a`) in Frankfurt, database name `qubell_0txe`. The earlier free database `qubell-db` expired on 2026-11-25 and stays suspended; Render will not resume that free instance. Both connection strings use this database's single role. Free Postgres expires 30 days after creation (this one on 2026-12-28).
- Required environment: `ConnectionStrings__Qubell`, `ConnectionStrings__QubellMigrations`, `App__RootDomain`, `ROOT_DOMAIN`, `App__PublicHttpsPort=443`, `DataProtection__CertificateBase64`, `DataProtection__CertificatePassword`, and the three `WebPush__` settings. The two domain settings must agree.
- First-admin bootstrap: `Admin__Email` and `Admin__Password`. Passwords require at least 12 characters, uppercase, lowercase, a digit and a symbol. Remove bootstrap settings after successful creation. Never print credentials in deployment logs.
- Set `ENABLE_WORKERS=1` (the default) for push delivery and maintenance. The container runs both workers with workstation GC to fit the preview service's memory limit. Free-tier sleeping still pauses background work; continuous restaurant operation requires an always-on instance.
- Remove `RENDER_RESET_SCHEMA` and obsolete `PG*` reset variables. Startup refuses destructive reset requests. Migrations run against the existing database; deploying/restarting must never drop its schema.
- Caddy owns Render's `PORT` (default 8080). The API listens on loopback 8081, Next.js on 3000. Do not set the public port to 8081 or 3000. Next standalone uses `HOSTNAME=0.0.0.0`; binding to 127.0.0.1 caused local-origin rewrite loops/TLS errors.
- Caddy binds the public port before migrations or Next.js so Render cannot select port 3000. All requests return 503 until a transient readiness file is created after the real API/database and frontend respond. The file is removed on startup and shutdown. Failure of the API, web, Caddy or an enabled worker stops the container for Render to restart.
- For a freshly started local container, run `BASE_URL=http://127.0.0.1:<published-port> node deploy/render/check-startup.mjs` to verify 503 during startup and 200 only when ready.
- After deployment run `node deploy/render/smoke.mjs`. It checks nested restaurant API and SignalR routing, exercises isolated demo data and deletes the demo session. For local container checks set `BASE_URL=http://127.0.0.1:18080` and `PUBLIC_ORIGIN=https://qubell.onrender.com`.
- `qubell.onrender.com` can serve the landing, demo, and account workspaces together in single-address mode. Use `/login` for staff and `/admin/login` for platform admin.

### Oracle (planned)

Staging and production deploy via GitHub Actions (`deploy.yml`) to Oracle Always Free ARM servers behind Cloudflare. Details in `docs/PLAN.md` sections 13–15. Migrator runs once per deploy before API/workers start.

## Backups and rollback

Documented in the plan; scripts live under `deploy/scripts/` once added.

## Phase 3 foundation

API uses versioned controllers and common result envelopes. Application registers infrastructure and FluentValidation. UnitOfWork owns commits; repositories never save. HTTP tenant adapters replace the migrator default. Signals remain no-op until Phase 4. Run the API with ConnectionStrings__Qubell and App__RootDomain; API never migrates.

## Phase 3 accounts

Cookie contains only a session id; each request revalidates account and tenant membership. Login failures use serialized, hashed identifier/IP throttle rows. Admin authentication uses email and password on the admin host; authenticator enrollment is not required (updated 2026-11-09). GET /auth/me issues XSRF-TOKEN; all writes require Origin and X-XSRF-TOKEN. Account password resets revoke all sessions atomically. Request URLs and EF exception details are excluded from API logs.

## Phase 3 restaurants and branches

Admin provisions tenants and branch accounts, archives/restores, and changes numbering mode in one PUT /admin/restaurants/{id}/numbering-mode. Owners manage branding, normalized PNG logos, review and social URLs and branch passwords. Owner and branch passwords need at least 8 characters with the four character classes; generated passwords stay 12 characters. Identity still requires 12 characters for the platform administrator bootstrap. Logos are accepted as JSON base64 (2 MiB max), decoded only as PNG/JPEG, stripped of metadata, and fitted to 512x512. Public logos return image bytes. Slugs remain permanent. Branch archival locks the branch, checks active/undoable orders, and revokes sessions; restore never restores old sessions.

## Phase 3 orders

Order writes lock branch then branch_counters until commit. AUTO skips reserved numbers; MANUAL requires a positive unreserved receipt. Every transition takes expectedRevision. Undo collect expires exactly at 30 seconds (branch QR claim window stays 3 minutes). READY saves event and outbox atomically; Phase 4 dispatch is deferred. Idempotent retries consume no number and issue a fresh hashed guest link, except cancelled orders. QR GET issues a fresh 24-hour link because plaintext tokens are never stored. Reset requires expectedRun and no active/undoable orders. Lists are bounded to 100 rows. Repositories return scoped entities/read rows mapped by Application, preserving the dependency direction rather than referencing Application DTOs from Infrastructure.

## Phase 3 guests and push subscriptions

Guest links are 32 random bytes encoded as 64 lowercase hex characters, hashed with SHA-256, and expire after 24 hours. Guest reads reveal review and social URLs only after collection. Subscriptions use known push provider HTTPS hosts and validated key sizes. Branch/counter locks serialize subscriptions with order transitions. Five endpoints maximum per order; an existing endpoint updates in place. Collection/cancellation deletes subscriptions; cancellation revokes guest links. Delivery remains Phase 4.

## Phase 3 reports

Reports support Today, Last7Days, Last30Days, and Custom. Custom accepts inclusive FromDate and ToDate up to 90 calendar days. The CSV uses the same period and branch filters as the dashboard. Its Breakdown column identifies branch, total, day, and hour records. Total and branch rows include both periods. Rates are exported as percentages, timings as seconds, and hours in the restaurant’s time zone. Cells are quoted and formula-leading text is escaped.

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

## Phase 4 real-time and workers

### Run API + workers locally

1. Postgres with roles from `deploy/postgres/init.sh`.
2. Migrator with `ConnectionStrings__QubellMigrations`.
3. API with `ConnectionStrings__Qubell`, `App__RootDomain`, and Data Protection settings as in Phase 3.
4. NotificationWorker and MaintenanceWorker with the same app connection string plus VAPID:

| Variable | Used by | Purpose |
|---|---|---|
| `WebPush__PublicKey` | API (options), NotificationWorker | VAPID public key |
| `WebPush__PrivateKey` | NotificationWorker | VAPID private key (never log) |
| `WebPush__Subject` | NotificationWorker | `mailto:` contact for push services |

Generate VAPID keys once per environment and keep them. Changing them invalidates every subscription.

```bash
dotnet run --project src/Qubell.API
dotnet run --project src/Workers/Qubell.NotificationWorker
dotnet run --project src/Workers/Qubell.MaintenanceWorker
```

Hub endpoint: `/hubs/orders` (also routed by Caddy). Counters join `branch:{id}`; owners join `restaurant:{id}`; guests `FollowOrder` with their token into `order:{id}` and `branch-queue:{branchId}`.

### Verify READY → push

Integration coverage: mark READY → outbox row → `IOutboxDispatchService` (NotificationWorker path) → fake `IWebPushSender`, plus hub tenant-isolation tests under `tests/Qubell.IntegrationTests/Realtime`.

## Local browser push and branch QR (2026-11-05)

Stack: qubell-postgres:5432, API:5062, Next:3001, HTTPS proxy:3443; root domain qubell.localhost, App__PublicHttpsPort=3443. Preserve ASPNETCORE_FORWARDEDHEADERS_ENABLED=true when launching the local API. Tenant /sw.js must return JavaScript through HTTPS at root scope; proxy routes it to Next.

API and notification worker require matching WebPush__PublicKey, WebPush__PrivateKey and WebPush__Subject. Ignored .env.local-run also keeps WEB_PUSH_PUBLIC/WEB_PUSH_PRIVATE launcher aliases. An invalid pair was replaced: reload old guest pages and Follow again to replace their subscriptions. Keep keys stable afterward. Never publish the env file/private key. Guest snapshots now supply the public key, so Next needs no duplicate key setting.

Local helper: `. .\.tmp\local-run\start-backend.ps1`, after stopping existing local API/worker processes. It starts API and both workers hidden without rebuilding and loads ignored env settings. Build first with `dotnet build Qubell.slnx` after backend changes. Existing `pnpm dev --port 3001` reloads frontend edits. Helper is workspace-local and gitignored.

Print from tenant /owner/branches: each branch -> Branch QR -> Print or Download PNG. Admin /restaurants lists each restaurant's branches with individual Branch QR buttons; admin /branches also has the control. Posters show names, bilingual instructions and readable URL. PNG encodes only https://{slug}.qubell.localhost:3443/b/{branchId}. Scan opens that branch's receipt entry directly. Per-order slips still open /o/{token}.

Phone retest: fresh order -> Follow my order -> grant permission -> wait for notifications-on -> close guest tab -> mark READY at counter. OS notification should appear; clicking should open that order. Use trusted HTTPS and allow browser/OS notifications. Ordinary-browser Web Push needs no installation on supported platforms; iOS platform restrictions remain. Physical delivery is not established by automated tests or push-service acceptance.

Automated coverage includes real VAPID signing/encryption, subscription persistence, independent dispatch after guest disposal, worker showNotification without a window, scoped receipt lookup, and bilingual phone-width journeys. Local HTTPS smoke confirms health, /sw.js, lookup, :3443 bearer URLs and public VAPID propagation.

## Open demo

Click `https://qubell.localhost:3443/demo?start=1` (or Try it now on the landing). No login. Enter a receipt number with New order; the cashier appears beside a small phone preview on wide screens and above it on phones. The preview selects the new order automatically and polls every three seconds through Ready, Collected, undo and Cancelled. Use its order selector to revisit an order, Show QR to scan with a phone, or the guest link to open a real tab. Follow enables sound only; the demo sends no real push. End demo deletes the session and revokes all its links. A demo lasts 30 minutes and permits 20 orders. Expired rows and old budgets are purged on later starts.

Apply the additive `AddIsolatedPublicDemo` EF migration with the local migrator/owner connection, then restart the API. Existing `pnpm dev --port 3001` reloads frontend edits; standalone web needs a rebuild/restart. Preserve App:PublicHttpsPort=3443 and App:RootDomain=qubell.localhost. No worker changes are needed. Contract changes: POST `/api/v1/demo/start`, `/end`, `/orders`; GET `/orders`; POST `/orders/{id}/{action}`; GET `/guest/orders/{token}` and `/orders/{id}/qr`. Writes require Origin and X-XSRF-TOKEN, including anonymous starts.

Regression checks: DemoServiceTests, DemoApiTests (real PostgreSQL 18 migration, isolation, lifecycle, expiry, cap, budgets, CSRF, guest mutation denial); Playwright `demo.spec.ts` in Arabic/English at phone width with accessibility checks. Journey gateway fixtures test frontend behavior; real API behavior is covered separately by integration tests.

Verification: solution build with warnings as errors; 52 unit, 32 integration and 3 architecture tests; 6 scoped Vitest tests; 52 unique demo/counter/guest/landing Playwright journeys across Arabic/English and light/dark; web build, lint and typecheck; live local HTTPS lifecycle smoke. Changed C# files pass formatting. Repository-wide formatting still reports existing line-ending/encoding violations in untouched files. Use `pnpm test` for unit tests and `pnpm e2e` for journeys. Local migration applied and API/workers restarted.

## Admin sign-in without an authenticator (2026-11-09)

Open https://admin.qubell.localhost:3443/login and enter the configured admin email and password. There is no code step. ADMIN_TOTP and Admin__AuthenticatorKey are no longer required; the obsolete local ADMIN_TOTP entry was removed from the ignored local environment file. First-admin setup still uses Admin__Email and Admin__Password. Existing enrolled accounts work without changing the database. Rebuild/restart the API after pulling this change; development web hot-reloads. The earlier screenshot PDFs are a capture from before this login simplification and include a now-retired verification screen.

Password-only admin verification: 55 unit, 33 integration, 3 architecture and 6 scoped Vitest tests pass; web build/typecheck/lint, changed-file formatting and real local HTTPS sign-in pass. 32 unique role journeys pass across Arabic/English and light/dark; the initial Arabic/light admin restaurant-creation form-state failure passed a focused rerun. Local API/workers have been restarted.


## Queue position and local verification - 2026-11-09

Before publication run the complete CI gates locally: dotnet restore; dotnet build --no-restore -warnaserror; dotnet format --verify-no-changes --no-restore; unit, integration and architecture tests; pnpm install --frozen-lockfile, lint, typecheck, build and e2e. CI 42587646850 failed Format (IDemoRepository whitespace, imports and UTF-8 BOMs); the format corrections are included. Stop local API/workers before rebuilding on Windows to avoid locked DLLs, then restart them. Queue smoke: create several orders, open the last guest link, mark predecessors ready or cancelled, and observe the count fall to "You're next" within three seconds. Updated screenshot atlas uses phone-proportioned continuation pages, removes retired authenticator screens, and captures the live HTTPS app in Arabic/English and light/dark.

Local results: 58 unit, 35 integration, 3 architecture and all 76 browser journeys passed. After final copy/layout edits, all 20 guest/demo journeys passed again; the four demo variants also passed viewport overflow checks at 320, 360, 390 and 430 CSS pixels. Restore/frozen install, warning-as-error build, full format verification, lint, typecheck, web production build and 6 Vitest checks passed. The demo selector previously forced a 390px viewport to 465px; constrained grid tracks and select width fix the cause. No push was performed.

## Match the counter to the till

In automatic numbering mode, open **Match your receipt number** under **New order**, enter the next receipt number and save. Verify that setting 77 on a fresh branch creates **#77** and then shows **78**. The counter skips receipt numbers already reserved. If the numbering run changes while the form is open, close and reopen the form before saving. The counter Playwright suite covers this flow in both languages and themes.

## Verify the branch QR claim

Apply `AddOrderBranchClaim` before starting the new API and workers. The migration adds a nullable timestamp and a partial index to existing orders. Previous app builds can read the expanded schema. To roll back the application, keep the additive schema in place.

Create two fresh Preparing orders at one branch. Open its printed QR URL twice and confirm the newer order opens first and the older order opens second. An additional scan shows the receipt form. From an automatically opened order, tap **Not your number?** and confirm receipt entry opens directly. A QR for a specific order still opens that order directly.

## Restaurant account and pickup checks

Run the reviewed AddBranchSocialUrl migration before starting this API. It adds one nullable column on branches, with no backfill. Older API versions can run with this column present. Keep it when rolling back the app to preserve saved links.

Test owner and cashier password creation and reset with eight characters including upper and lower case, a digit and a symbol. Generated passwords are 12 characters. The platform administrator bootstrap remains at 12 minimum. Confirm active sessions skip the login form, and successful logout reaches the public homepage.

In the owner branch settings, save a social link with no review link. Collect an order and check the social link on the guest receipt. Undo within 30 seconds and check that both links disappear. Confirm that clearing the field hides the link on later receipts. The QR claim window remains three minutes.

## Branding, logo and opening animation

Apply `AddRestaurantKitchenScene` before starting the new API. It adds `restaurants.kitchen_scene` with default `GRILL` and a check constraint; existing restaurants keep working and older app builds ignore the column. To roll back the application, leave the column in place.

In **Branding**, set both colours, save and verify the header immediately. Check first navigation, switching restaurants, and the guest receipt with light and deep palettes. The receipt stays white and the animated queue uses the same tickets for every restaurant.

## Check the landing hero

After changing the hero layout, run `pnpm e2e landing.spec.ts` from `web/` after building. The landing tests check number clearance at phone, landscape, and desktop sizes in Arabic and English, plus Ready and reduced motion.

## Refresh the landing footage

The landing clips in `web/public/media/landing/{ar,en}` are filmed from the real app. After a UI change to the counter or guest page, from `web/`: run `pnpm build`, then `pnpm exec playwright test -c scripts/film/playwright.film.config.ts` (about 5 minutes; frames land in the gitignored `web/.film/`), then `node scripts/film/encode.mjs`, which writes each clip as VP9 WebM plus a JPEG poster. Use `node scripts/film/sheet.mjs .film/ar/journey out.png 1 60 120` to look at frames before encoding. Restaurant names and colours in the footage are samples, defined at the top of `footage.spec.ts`; the counter clip shows a real QRCoder QR for https://qubell.store (`scripts/film/sample-qr.png`). Review captures: `node scripts/film/review.mjs <dir>` and `node scripts/film/stations.mjs <dir> <width> <height> <ar|en>` against the local site.

## Single-address deployment and restaurant demo

The Render entrypoint enables `SINGLE_HOST=true` by default and sets `App__SingleHost` to the same value. Set `ROOT_DOMAIN` and `App__RootDomain` to the actual public hostname (for example `qubell.onrender.com`). Proxy `/r/*/api/*`, `/r/*/hubs/*` and `/admin/api/*` to the API without changing their paths. For a local startup set both mode flags to true and route those same prefixes through the HTTPS proxy. Set `SINGLE_HOST=false` to roll back to legacy host routing.

Open `/admin/login` for the existing platform administrator, create an owner, restaurant and branch account, and sign in as owner on `/login` to set colours and logo. Use `/login` with the restaurant code and branch credentials at the cashier. Print **Branch QR** from the admin or owner workspace. Create a Preparing demo order immediately before scanning. An automatic scan claims one order for up to the three-minute eligibility window, and Ready should update the guest phone without refresh.

## Ready buzzer and staff branding

Visit a guest order in Arabic and English at phone width. Check that the neutral receipt stays dominant, the printer and Follow button use the restaurant's primary colour, and the slot lip, ticket clip, games button and review link use its secondary colour. Follow the order to see the enabled-alert stamp, then mark it Ready and Collected at the cashier to check the receipt stamps and the optional review link. Repeat in the demo phone preview. Collected shows no queue rail, and its stamp uses the primary colour's hue. Check a very pale primary colour, a seven-digit receipt number at 320px, and that the Ready stamp stays on one line.

For a guest-only design change, film the landing clips and the two branding stills from `web/` with `pnpm exec playwright test -c scripts/film/playwright.film.config.ts --grep 'guest journey|branding (GRILL|COFFEE)'`, then run `node scripts/film/encode.mjs --guest`. Check the waiting and Ready posters, the guest journey, and the Grill and Coffee stills in Arabic and English.

For a landing palette change, run `pnpm exec playwright test e2e/landing.spec.ts` after `pnpm build`. Check the teal hero and close, the mint Ready button, and the quiet hero on the light palette.

For FAQ copy changes, update `landing.faqs` in both message files and keep their order aligned. Open the final question in Arabic and English and confirm its answer appears and closes the previous answer.

For changes to guest audio, Follow, or order polling, run the audio unit tests in `web/src/features/guest/lib/readySound.test.ts` and the guest journey in `web/e2e/guest.spec.ts`. Also verify on a real Android phone with Chrome and an iPhone with Safari using trusted HTTPS.

1. Open a Preparing guest order with notifications disabled for the site so you can identify in-page audio. Tap **Follow my order** and confirm one short buzz.
2. Switch to another browser tab. Once the confirmation buzz ends, mark the order **Ready** at the cashier. Confirm the Ready buzzer repeats while the guest tab is still in the background.
3. Return to the guest tab and tap **On my way**. Confirm the buzzer stops. With a fresh order, repeat using **Stop alerts** before Ready and confirm the page stays quiet. Record the browser and OS versions. Check screen lock separately because the OS can suspend page audio.

Regenerate the Ready buzzer with `node web/scripts/sounds/buzzer.mjs` and the keep-awake track with `node web/scripts/sounds/keep-awake.mjs` from the repository root.

Branding: the owner edits it under Owner → Branding; the admin edits any restaurant from the Restaurants tab with the Branding button on its row. The cashier header shows the logo (or initials) and a colour stripe after the next page load.

