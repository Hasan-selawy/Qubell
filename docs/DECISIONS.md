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

Cookie contains only a session id; each request revalidates account and tenant membership. Login failures use serialized, hashed identifier/IP throttle rows. Admin authentication uses email and password on the admin host; authenticator enrollment is not required (updated 2026-11-09). GET /auth/me issues XSRF-TOKEN; all writes require Origin and X-XSRF-TOKEN. Account password resets revoke all sessions atomically. Request URLs and EF exception details are excluded from API logs.

## Phase 3 restaurants and branches

Admin provisions tenants and branch accounts, archives/restores, and changes numbering mode in one PUT /admin/restaurants/{id}/numbering-mode. Owners manage branding, normalized PNG logos, review and social URLs and branch passwords. Owner and branch passwords need at least 8 characters with the four character classes; generated passwords stay 12 characters. Identity still requires 12 characters for the platform administrator bootstrap. Logos are accepted as JSON base64 (2 MiB max), decoded only as PNG/JPEG, stripped of metadata, and fitted to 512x512. Public logos return image bytes. Slugs remain permanent. Branch archival locks the branch, checks active/undoable orders, and revokes sessions; restore never restores old sessions.

## Phase 3 orders

Order writes lock branch then branch_counters until commit. AUTO skips reserved numbers; MANUAL requires a positive unreserved receipt. Every transition takes expectedRevision. Undo collect expires exactly at 30 seconds (updated 2026-12-20; branch QR claim remains 3 minutes). READY saves event and outbox atomically; Phase 4 dispatch is deferred. Idempotent retries consume no number and issue a fresh hashed guest link, except cancelled orders. QR GET issues a fresh 24-hour link because plaintext tokens are never stored. Reset requires expectedRun and no active/undoable orders. Lists are bounded to 100 rows. Repositories return scoped entities/read rows mapped by Application, preserving the dependency direction rather than referencing Application DTOs from Infrastructure.

## Phase 3 guests and push subscriptions

Guest links are 32 random bytes encoded as 64 lowercase hex characters, hashed with SHA-256, and expire after 24 hours. Guest reads reveal review and social URLs only after collection. Subscriptions use known push provider HTTPS hosts and validated key sizes. Branch/counter locks serialize subscriptions with order transitions. Five endpoints maximum per order; an existing endpoint updates in place. Collection/cancellation deletes subscriptions; cancellation revokes guest links. Delivery remains Phase 4.

## Phase 3 reports

Compare each report with the immediately preceding span of the same number of local calendar days. Presets include today, so the current period can be in progress. Completion and cancellation rates divide each status count by orders created in the cohort. Rates are absent for zero orders. Overall timing medians and means use individual order timings. Volume charts use the local creation date and hour.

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

## 2026-11-04 — Phase 4 real-time and workers

**Decision:** Ship SignalR `/hubs/orders` with revisioned `Changed` signals, Postgres `pg_notify('outbox')` plus `FOR UPDATE SKIP LOCKED` claiming, Lib.Net.Http.WebPush via `IWebPushSender`, and separate Notification/Maintenance workers. Retry backoff is 5s/15s/45s (max 5) with a 10-minute stale expiry per plan §8 (stricter than pager.Net).

**Context:** Phase 4 done-when is READY → push end to end in tests, with hub tenant isolation.

**Consequence:**

- Outbox/cleanup repositories ignore tenant query filters and take explicit restaurant ids so workers can run with `NullCurrentTenant` bypass.
- Claim uses `Database.SqlQuery` for `UPDATE … RETURNING` because EF cannot compose global filters over non-composable SQL.
- Push click URL does not embed the guest token (tokens are hashed only); the service worker (Phase 5) opens/focuses the existing `/o/{token}` client using payload `orderId`/`tag`.
- Hub FollowOrder/JoinBranch/JoinRestaurant behaviour is covered with unit tests (pager.Net style). WebApplicationFactory SignalR clients rewrite Host to localhost, which breaks tenant resolution; broadcast targeting is covered by `SignalROrderSignals` unit tests plus READY signal recording integration tests.
- No new package versions beyond section 11; `Lib.Net.Http.WebPush` is referenced from Infrastructure.

## 2026-11-04 — Phase 5 frontend

**Decision:** Ship the Next.js app in `web/` as UI only. `proxy.ts` does the host rewrites. Data goes through the generated OpenAPI client. Playwright runs the guest, counter, owner, and admin journeys in Arabic and English, light and dark, at phone width.

**Context:** Phase 5 is done when those journeys pass. Waiting games stay. Admin numbering stays a single `PUT /api/v1/admin/restaurants/{id}/numbering-mode`. The landing page keeps the pager.net Index layout, copy, colours, and imagery.

**Consequence:**

- No Route Handlers or Server Actions for data. Server Components fetch only public branding.
- That branding call uses `node:http`. `fetch` drops a custom Host header, and the API's `TenantHostOnly` filter resolves the restaurant from Host, so a dropped header is a 404 in production as well as in the test gateway.
- Controls are hand-built on native elements. `@radix-ui` is not in plan §11, so the shadcn Radix layer was not added. Two packages sit outside that list because the listed ones require them: `@tailwindcss/postcss` 4.3.3 and `@types/react-dom` 19.3.0. No version uses a range.
- Playwright does not start Postgres or the .NET process. `web/e2e/support/gateway.mjs` answers `/api` and `/hubs` and proxies every other request to the standalone Next server. It enforces host tenancy, Origin + XSRF, revisions, idempotency keys, and the SignalR JSON protocol over server-sent events. Each test creates its own tenant, so the matrix can run in parallel. axe checks the same pages.
- Windows Node does not resolve `*.localhost`. `e2e/support/dns.mjs` maps `*.qubell.localhost` to `127.0.0.1` for Playwright's APIRequestContext; Chromium already special-cases `*.localhost`.
- `public/sw.js` stores the guest token in IndexedDB and does not read a guest URL from the push payload.
- Owner branding applies CSS variables via `documentElement.style` after save so CSP (`style-src` nonce) is not broken by injecting a `<style>` tag from the client.
- `.github/workflows/ci.yml` gains a `frontend` job: pnpm 12.16.1, Node 26.13.0, lint, typecheck, `next build`, then Playwright.

## 2026-11-04 — Windows line endings and Migrations analyzers

**Decision:** `* text=auto eol=lf` in `.gitattributes`, plus a nested `src/Qubell.Infrastructure/Migrations/.editorconfig` that disables CA1861/IDE0161.

**Context:** With `core.autocrlf=true`, `dotnet format --verify-no-changes` reported ENDOFLINE on Windows, and Roslyn sometimes missed the root `**/Migrations/*.cs` glob so CA1861 failed `-warnaserror`.

**Consequence:** Working trees and CI agree on LF. Migrations stay generated-code silent for namespace style and CA1861 on Windows and Linux.

## 2026-11-05: Ordinary-browser push and static branch QR

Keep per-order slip QRs and add fixed /b/{branchId} URLs per branch. No restaurant QR or guest branch picker. Receipt numbers intentionally provide limited guest access; only current-run active orders resolve, with durable rate limits. Lookup issues a fresh bearer without revoking earlier slips. No schema or package change.

The API supplies the public VAPID key so API/web environment divergence cannot silently disable push. Private keys stay server-side. Validate key-pair correspondence locally and replace browser subscriptions with obsolete keys. Do not gate ordinary-browser push on standalone mode. Unsupported iOS tabs retain in-page sound; installation remains an optional platform-specific alternative. READY notifications only; no reminders or pairing.

Preserve PublicOrigin/PublicHttpsPort, HTTPS GET /api CSRF behavior and forwarded headers. Keys remain in ignored .env.local-run. Background hosts register only background services.

## 2026-11-05: Open isolated cashier demo

Port pager.Net public-demo business rules into the current frontend phase as explicitly requested: 30 minutes, manual receipt numbers, 20 orders, revisions, three-minute collection undo, no login and no real Web Push. Keep three dedicated demo tables rather than creating fake restaurants or accounts. Budgets: 5 starts/address/hour, 100 globally/hour, 200 writes/session/hour and 8,000 reads/capability/hour. Store only capability hashes; derive guest links with HMAC so idempotent create and session reload return the same URL. Order keys are scoped by session.

Use existing product cards and the real guest screen in a same-origin iframe, with polling instead of a separate demo hub. The phone follows a newly created order; its selector can revisit previous orders. Keep external guest-tab access. Additive AddIsolatedPublicDemo migration creates only demo tables/indexes/constraints; reviewed for no existing-table changes and a cascade confined to demo data. Downgrade drops only demo tables. No packages added.

## 2026-11-09: Admin sign-in uses email and password only

User explicitly requested removal of the admin authenticator-code requirement. This supersedes the original TOTP login/bootstrap choice in Phase 3. Remove the code UI, verification endpoint and bootstrap key handling; keep the existing credential and session protections. Preserve the RequiresTwoFactor response field as false for compatibility. Existing enrolled and unenrolled admins follow the same login path. No packages or migration.


## Queue position and local verification - 2026-11-09

Queue position follows pager.Net rules: count earlier PREPARING orders by sequence, independent of receipt number. READY, COLLECTED and CANCELLED predecessors do not count; zero displays "You're next". Use existing guest GETs and three-second waiting polling rather than exposing branch groups to anonymous guests. Demo remains isolated and sends no push.

## 2026-11-15: Line & Bell is the applied visual system

Apply the Line & Bell handoff across the Next.js UI: landing, guest, cashier, owner, admin, sign-in, and the open demo chrome. Keep behaviour, APIs, demo isolation, and the separate `/demo` route. Landing links to `/demo?start=1` and does not create a session. Teal `#14BBA6` is a fill with navy text. The Ready guest surface is `#04282A` in both themes. Changa and Rubik are self-hosted. No new packages.

## 2026-11-12: Redesign brief preserves behavior and establishes Qubell's own identity

The user requested a complete design-model prompt for landing, guest, and restaurant screens, then clarified that resemblance to Dorak is the reason for redesign. [QUBELL-REDESIGN-PROMPT.md](QUBELL-REDESIGN-PROMPT.md) treats the existing UI as a behavior inventory, allows a new visual identity and page structure, and uses Dorak only as a contrast reference. Restaurant scope includes cashier and owner workspaces; admin is secondary context. This documentation makes no runtime, API, or deployment change.

## 2026-11-16: Landing tells the queue by scrolling

User asked for scroll-driven content on the landing. The queue section pins a guest phone while the countdown passes beside it (3 ahead, 2, 1, next, Ready); steps switch on IntersectionObserver crossings, not per scroll frame, and the phone uses the guest `ordersAhead` plural so it reads like the real page. How-it-works draws its line and lights each step; section headings rise from a clip; counter column rules draw. Scroll-linked parts use native CSS scroll timelines behind `@supports (animation-timeline: view())`; all motion sits behind `prefers-reduced-motion: no-preference`, and the default state is the finished page. No inline styles (the page CSP drops them). Also fixes the brand-studio input overflowing phones (`box-sizing`) and makes the phone-width screenshot strip a labelled, focusable region (axe `scrollable-region-focusable`). No new packages.

## 2026-11-24 � Temporary Render cutover for Qubell

**Decision:** Replace the live `qubell.onrender.com` pager.Net service with an all-in-one Qubell container (`docker/render.Dockerfile`) while Oracle/Cloudflare remain Phase 6+.

**Context:** User asked to deploy the redesign to Render. The existing free web service pointed at pager.Net; Qubell still lacked Dockerfiles and a multi-service compose stack.

**Consequence:**
- pager.Net on that URL is taken down.
- One container runs migrator (boot), API, Next.js, both workers, and Caddy on `$PORT`.
- Existing Render Postgres is reused with a schema reset (`RENDER_RESET_SCHEMA=1` on first boot); both connection strings use the single Render DB role (no `qubell_owner`/`qubell_app` split on free Postgres).
- Tenant subdomains under `*.qubell.onrender.com` are not available; apex + `/demo` work. Custom domain wildcards wait for Oracle/Cloudflare.
- Individual images in `docker/*.Dockerfile` stay for the planned Oracle compose path.


## 2026-11-24 - Repair Render deployment without hiding failures

Reproduce the complete production image locally under 512 MB/0.5 CPU before deployment. Keep workers enabled; use workstation GC rather than silently dropping push functionality. Separate public/API ports, use Next standalone's wildcard bind, and terminate on child-process failure. Remove destructive reset-on-start and false health responses. Reject weak bootstrap passwords before updating Render. Use Render's authorized private Git repository instead of a 24-hour image registry. Custom domains remain necessary for tenant/admin subdomains; the onrender URL serves the public demo.


## 2026-11-24 - Bind the Render ingress before internal services

A real Render deploy selected Next port 3000 while the entrypoint waited for API readiness before starting Caddy. Bind Caddy first and use an HTTP 503 readiness gate, retaining the full application checks. This satisfies port discovery without pretending startup is healthy. Add an executable startup regression check and test with 512 MB/0.1 CPU limits.

## 2026-11-28: Jordanian Arabic and light by default

The user said the Arabic read as machine-written, then asked for Jordanian rather than formal MSA, and asked for light mode by default. Visible Arabic strings use Amman colloquial Arabic: "الزبون", "موبايل", "تحت التحضير", "هسّا", short sentences, no Gulf words, and no English rhetoric translated word for word. Short controls stay familiar (احفظ، سكّر، اطبع). The admin owners tab is "المالكين" so it never contains the restaurants tab name. Facts are unchanged. The demo uses "Qubell" and Western digits like the rest of the UI. The landing hero now takes the guest `ordersAhead` ICU plural instead of filling "{count}" into a fixed plural, which had produced "1 طلبات" and "1 orders". About 55 old landing keys that no page renders were left untouched. `<html data-theme>` is now always set: light unless the visitor picked dark with the theme switch; the OS dark setting is no longer followed. No packages, API or schema changes.

## 2026-11-29: Match automatic numbering to the till

An authenticated cashier can set the next automatic receipt number to a value from 1 to 999,999,999 for their branch. Saving sets `LastNumber` to the chosen value minus one, advances the queue revision, and records `branch.set_next_number` with the actor and branch. It keeps the existing run and order history. Lower numbers are allowed. The label shows the starting number, so the number assigned can be higher when a number is reserved or another till creates an order first.

The write uses the existing branch lock and a run check. The endpoint refuses manual mode. The host-bound session guard returns 401 for a session replayed on another restaurant's host. The existing counter model holds the change without a schema migration.

## 2026-11-29: A branch QR opens the latest unclaimed order

The branch QR opens the newest available Preparing order created in the past three minutes for that branch and run. The branch lock prevents two scans from claiming the same order. Older orders, Ready orders and already claimed orders go through manual entry. Guests who scan out of purchase order can still see the wrong receipt number. The correction link takes them straight to manual entry without making another automatic claim. Receipt-specific QR links continue to open their own orders directly.

## 2026-11-29: The guest waits at a ticket rail in the restaurant's own kitchen

The user asked for a more creative waiting page with a cooking animation, keeping the orders-ahead count. They chose: the scene follows the real queue, the owner picks the kitchen (grill, coffee, bakery, juice), the waiting games stay as a secondary option, and the "ticket rail" structure. A slow opening in the restaurant colour with its logo plays when a QR is opened.

The scene's activity and the rail move only with `ordersAhead` and the order status. There is still no time estimate or progress percentage. The kitchens are drawn as simple line geometry rather than pictures, because no illustration assets exist and the Line & Bell style is already line-drawn. `restaurants.kitchen_scene` is a text column with a check constraint and default `GRILL` (migration `AddRestaurantKitchenScene`, additive). `BrandingRequest.KitchenScene` is optional; leaving it out keeps the saved scene, so older clients cannot reset it. The splash's entrance and exit use only movement and scale, never opacity, so its text always meets contrast. The demo stays without a splash so the phone simulator switches orders instantly.

## 2026-11-30: The landing page opens at full volume

The user asked for a landing page redesign that matches the new guest experience, with video like dorakjo.com but not copied, and chose real Qubell footage and a free hand on everything except the logo. The chosen direction, "The Call", turns the counter shout into the page: the hero is signal yellow (#ffd84a) filled with shouted order numbers in Alexandria, a variable face where weight is volume, and a Ready button silences it while the hero phone plays the real Ready flood. Below it the page is calm: a statement, one order followed down a single axis of four stations (counter, scan, ticket rail, ready) whose sticky stage swaps to each station's real clip, four kitchen scenes in sample restaurant colours, the counter features (number on the button, matching receipt numbers, the branch QR, undo), questions and the demo call to action. Footage is filmed from the real app, frame by frame on Playwright's fake clock with every CSS animation seeked to the same virtual time, and encoded to VP9 WebM with Playwright's bundled ffmpeg (`web/scripts/film`); restaurant names in it are invented and labelled as samples. No testimonials, logos, prices or usage numbers are claimed. The shouted numbers are drawn from a data attribute so they stay out of the text and accessibility tree. Every clip is muted, has a pause button and does not autoplay under reduced motion. The old landing components (HeroStage, QueueStory, BrandStudio) and their Line & Bell landing rules are removed. The e2e gateway accepts a restaurant `name` so the footage can show sample restaurants. No new packages; Alexandria is an OFL font file self-hosted like Changa and Rubik.

## 2026-11-30: Admin and restaurant workspaces share one address

Staff use a restaurant code, username and password on `/login`. The account role selects the owner or cashier workspace. Platform admins use `/admin/login` on the same address. Existing tenant membership checks, host-only cookies, CSRF and role policies apply. The path selects the workspace. It grants no permission. Existing printed links from a legacy subdomain deployment should be regenerated for the single-address deployment.

## 2026-11-30: Give the landing hero numbers their own space

Place the animated order numbers above the hero copy so the headline stays readable on short screens and in both languages. Preserve the Ready interaction and the quieter numbers it reveals.

## 2026-11-30: Keep the guest order details on a neutral surface

Use an approximate 60/30/10 colour balance while the order is preparing. The header and order details sit on white in light mode and on the dark theme surface in dark mode. The primary restaurant colour fills the kitchen panel and follow action. A distinct secondary colour fills the ticket rail panel. On Ready, the kitchen and ticket rail take the full primary colour while the receipt and pickup instructions keep their neutral background.

## 2026-11-30: Route nested restaurant endpoints through Render ingress

Use a regular expression for Caddy's backend path match. A restaurant API or SignalR request contains one slug segment followed by an endpoint path of any depth. The ingress forwards the original path so ASP.NET can resolve the restaurant before applying account and role checks.

## 2026-11-30: A real buzzer, and the restaurant's brand on every staff screen

The user reported no sound on the phone at READY and asked for a harsher alarm. The Follow tap plays a short audible buzz to unlock playback on iPhone. READY loops the same media element until "On my way" so it can ring without depending on page timers. Safari 17+ uses `navigator.audioSession.type = "playback"` where supported. `ready-buzzer.wav` is a synthesized three-pulse pager rattle generated by `web/scripts/sounds/buzzer.mjs`.

Preserve the background audio method introduced in `7b24c4b`. The Follow gesture starts a separate, continuous, unmuted 30 Hz track and guest polling stays enabled in hidden tabs. Muted or silent tracks can lose the browser's audible playback status, which can suspend the guest page before it sees READY. The 10-second track is quiet and low enough to be unobtrusive on phone speakers while still registering as media playback. The browser and OS control suspension, and supported Web Push can still alert guests after the page closes.

The user asked for customization on the cashier and admin dashboards as well. Staff headers (cashier, history, owner) now show the restaurant's logo, or its initials, with a stripe in its colours, read from `--accent` because the dark theme's `--brand` outranks the tenant style. Admins can set any restaurant's colours, language, kitchen scene and logo with `PUT /api/v1/admin/restaurants/{id}/branding` and `/logo` (admin scope only, audited as `restaurant.branding` and `restaurant.logo`), through the same editor the owner uses; the admin list shows each restaurant's logo and colours. Admin reads of logos bypass the tenant query filter explicitly. No new packages and no schema change.

## 2026-12-01 — Use the receipt-printer design for the guest order page

Keep the broad neutral receipt and surrounding surface across Preparing, Ready and Collected. Map the red areas in the reference to the restaurant's primary colour and the yellow areas to its secondary colour. The live tickets hang above the slot. The perforated stub carries the Follow and game controls, an enabled-alert stamp, or the Ready stamp. Collection adds a detached stamp and shows the existing review link where configured. The guest and demo share this layout and the existing Follow and polling hooks.

Record the landing page's guest footage from the receipt layout with sample restaurants and both brand colours. Use the full queue as the waiting poster so visitors with reduced motion see the current design.

Show custom branding with two static receipt examples and a sentence at the end of the landing page's guest journey. This keeps the examples close to the order flow and saves visitors four additional video loads.

## 2026-12-01 — Use the shared Qubell palette on the landing page

Use Qubell teal and navy for the initial hero, closing section and marketing controls. The Ready button uses pale mint and a navy outline on the teal hero. Pressing Ready exposes the quiet theme surface. Sample receipt footage demonstrates restaurant branding.

## 2026-12-02 — Refresh the landing FAQ

Use the supplied Arabic wording and align the English FAQ with it. The POS answer describes coordination with the restaurant's provider and the two receipt numbering options. The new final answer invites visitors to request a demo with their logo and colours.


## 2026-12-20 — Simplify restaurant workspaces

Use one light palette and one animated receipt queue. Preserve legacy scene data during rollout. Restaurant identity comes from the logo, primary actions and secondary accents. Use the existing scoped branch settings for one optional social profile alongside the review link, so branches can promote different accounts.

Owner and branch passwords accept eight or more characters with the existing four character classes. This trades some minimum length for easier staff entry. Keep generated passwords at 12 characters, existing credentials valid, and platform bootstrap requirements unchanged. Separate the platform entry point from public restaurant sign-in. Redirect by verified account role and return to the public homepage only after confirmed logout.

Keep creation and account lists side by side on larger displays. Search owners by login or name and restaurants by name or code. The cashier toolbar leaves the available width for queues, with elapsed minutes measured from creation or readiness.

Pin the existing Microsoft.AspNetCore and EF Core packages at 10.0.16 so restore stays warning-free under TreatWarningsAsErrors. Identity 10.0.14 is covered by GHSA-47j5-f64q-w7xc and GHSA-fq9x-gv3c-8fxr. Keep the other package pins unchanged.

## 2026-12-26 — Polish the guest receipt

Keep the printer, receipt, torn slip and link tickets. Say each state once: the live queue rail shows only while an order is preparing or ready, and the Collected stamp carries that message alone. Print the brand colours flat, without a dark gradient, so the printer matches what the restaurant picked.

Derive the page tint, shadows and stamp ink from the primary colour. Cap the ink's lightness in OKLCH, with the Qubell teal as the fallback, because pale brand colours are unreadable as ink on white paper. Set the order number in Changa to match the rail ticket and the stamps. Put the review link first because it matters most to the restaurant.
