# Qubell rebuild plan

Prepared Oct 30, 2026. Every version number in this plan was checked against the package registries on that date.

**How to use this plan:** give this file and the current pager.Net code to the AI. The code is the source for the business rules; this plan decides the structure, stack, and setup.

---

## 0. Decisions at a glance

| Area | Decision |
|---|---|
| Backend | .NET 10 LTS, ASP.NET Core Web API with controllers, Tawkeed-style layers |
| Database | PostgreSQL 18 with EF Core 10, code-first |
| Frontend | Next.js 16 (App Router), React 19, TypeScript |
| Real-time | SignalR |
| Guest alerts | Web Push plus in-page sound |
| Background work | Separate worker projects using a Postgres outbox table; no RabbitMQ |
| Restaurants | One app and one database; each restaurant gets a subdomain |
| Production | `qubell.store` (3 years) plus one mailbox (4 years), from Hostinger |
| Staging | `qubell-stg.com` (3 years), same subdomain setup, no mailbox |
| Hosting | Cloudflare (free) plus two Oracle Always Free ARM servers |
| CI/CD | GitHub Actions, with branches `main` → `staging` → `production` |
| Cost | Only the domains and the mailbox |

## 1. Business scope

**Keep**
- **Account types:**
  - Admin: the platform owner.
  - Owner: a restaurant owner.
  - Branch: one shared counter login per branch.
  - Guest: no account; uses the QR link.
- **Admin** creates owners, restaurants (each with a subdomain and time zone), and branches. The admin also resets passwords and archives or restores branches. Owners can't sign themselves up.
- **Owner** watches orders and reports, edits branding (colors and logo) and each branch's review and social links, and resets branch passwords.
- **Counter (branch login):**
  - Enter a receipt number to create an order and print its QR slip.
  - Mark an order READY, or undo READY.
  - Mark it COLLECTED, and undo collection within 30 seconds.
  - Cancel an order that is PREPARING or READY.
  - See the history page of collected and cancelled orders.
  - Reset numbering to 1, only when no active or undoable orders remain.
- **Guest:**
  - Scans the QR and sees the order status live.
  - Taps "Follow my order" once to get a sound when it's READY, plus Web Push on Android and computers.
  - Sees the branch's optional review and social links after collection.
  - Can't mark the order collected.
- **Reports:**
  - Overall and per branch: order counts, completion and cancellation rates, preparation time, and pickup wait.
  - Periods: today, 7 days, 30 days, or up to 90 custom days, using the restaurant's local calendar.
  - Daily trends, order volume by local hour, and changes from the preceding period of equal length.
  - CSV export for the active report filters.
- **Languages and look:** Arabic (default) and English, a light interface, restaurant branding on counter and guest pages.
- **Privacy:** no customer personal data and no per-staff metrics.

**Drop**
- Email (SMTP and email confirmations).
- The installable app and its pairing codes.
- Cashier reminders.

**To decide**
- Automatic order numbering (hidden in the current app). The recommendation is to drop it for v1.
- The waiting games.

**Known limit:** on iPhone, a plain web page can't receive push notifications. iPhone guests get the sound only while the page is open.

## 2. Repository layout

```
qubell/
  .github/workflows/     ci.yml, deploy.yml
  deploy/                docker-compose.yml, Caddyfile, .env.example, postgres/init.sql, scripts/ (deploy.sh, backup.sh)
  docker/                api.Dockerfile, worker.Dockerfile, migrator.Dockerfile, web.Dockerfile
  docs/                  ARCHITECTURE.md, DECISIONS.md, RUNBOOK.md
  src/                   backend (section 3)
  tests/                 backend tests
  web/                   Next.js app (section 9)
  Qubell.slnx  global.json  Directory.Build.props  Directory.Packages.props
  .editorconfig  .gitignore  .dockerignore  README.md  AGENTS.md (rules for the AI, section 16)
```

## 3. Backend

### 3.1 Projects

| Project | Type | Purpose | References |
|---|---|---|---|
| `Qubell.API` | ASP.NET Core Web API | Controllers, SignalR hub, auth, middleware | Application, Shared |
| `Qubell.Application` | Class library | Business logic: services, DTOs, validators, mappers | Infrastructure, Shared |
| `Qubell.Infrastructure` | Class library | EF Core, Models, repositories, integrations | Shared |
| `Qubell.Shared` | Class library | Common types used by every project | — |
| `Workers/Qubell.NotificationWorker` | Worker service | Sends READY alerts from the outbox | Application, Shared |
| `Workers/Qubell.MaintenanceWorker` | Worker service | Scheduled cleanups | Application, Shared |
| `Tools/Qubell.Migrator` | Console app | Applies migrations, creates the first admin, then exits | Infrastructure, Shared |

Dependencies run one way: API → Application → Infrastructure. Each layer has a `Startup.cs` with one extension method (`AddApplicationLayer()`, `AddInfrastructureLayer()`).

### 3.2 Folder structure

```
src/
  Qubell.API/
    Controllers/V1/
      BaseApiController.cs
      AuthController.cs
      Admin/      OwnersController.cs, RestaurantsController.cs, BranchesController.cs
      Owner/      RestaurantController.cs, BranchesController.cs, OrdersController.cs, ReportsController.cs
      Counter/    OrdersController.cs, RunsController.cs
      Guest/      GuestOrdersController.cs, PushSubscriptionsController.cs
      Public/     TenantsController.cs, LogosController.cs
    Hubs/          OrdersHub.cs, IOrdersHubClient.cs
    Authentication/ CookieSetup.cs, Policies.cs, SessionValidator.cs
    Filters/       ValidationFilter.cs, SameOriginFilter.cs, AdminHostOnlyAttribute.cs, TenantHostOnlyAttribute.cs
    Middleware/    ExceptionHandler.cs, TenantResolutionMiddleware.cs, SecurityHeadersMiddleware.cs
    Services/      HttpCurrentUser.cs, HttpCurrentTenant.cs, SignalROrderSignals.cs
    Program.cs  appsettings.json  appsettings.Development.json  appsettings.Staging.json  appsettings.Production.json
  Qubell.Application/
    ApiModels/
      AuthDtos/  AdminDtos/  RestaurantDtos/  BranchDtos/  OrderDtos/  GuestDtos/  ReportDtos/
    Services/
      Abstractions/  IAuthService.cs, IAdminService.cs, IRestaurantService.cs, IBranchService.cs,
                     IOrderService.cs, IOrderQueryService.cs, IGuestService.cs, IPushSubscriptionService.cs,
                     IReportService.cs, IOutboxDispatchService.cs, ICleanupService.cs,
                     ICurrentUser.cs, ICurrentTenant.cs, IOrderSignals.cs
      AuthService.cs  AdminService.cs  OrderService.cs  ...
    Validators/    one per request DTO
    Mappers/       OrderMapper.cs, RestaurantMapper.cs ... (Mapperly)
    Options/       AppOptions.cs, OrderPolicyOptions.cs, PushOptions.cs, SessionOptions.cs, ThrottleOptions.cs
    Startup.cs
  Qubell.Infrastructure/
    Context/       QubellDbContext.cs, DesignTimeDbContextFactory.cs
      Configurations/  one class per model
    Models/        EntityBase.cs, AppUser.cs, UserSession.cs, Restaurant.cs, RestaurantOwner.cs, RestaurantLogo.cs,
                   Branch.cs, BranchAccount.cs, BranchCounter.cs, Order.cs, OrderEvent.cs, GuestLink.cs,
                   PushSubscription.cs, NotificationOutboxItem.cs, PushDelivery.cs, LoginThrottle.cs, AdminAuditLog.cs
      Enums/       AccountKind.cs, OrderStatus.cs, OrderEventType.cs, EventActor.cs, OutboxStatus.cs, DeliveryStatus.cs, Language.cs
    Repositories/
      Abstractions/  IRepository.cs, IRestaurantRepository.cs, IBranchRepository.cs, IOrderRepository.cs,
                     IOrderEventRepository.cs, IGuestLinkRepository.cs, IPushSubscriptionRepository.cs,
                     IOutboxRepository.cs, IReportRepository.cs, ISessionRepository.cs, IThrottleRepository.cs
      Repository.cs  (generic base)  RestaurantRepository.cs  OrderRepository.cs  ...
    UnitOfWork/    IUnitOfWork.cs, UnitOfWork.cs
    Interceptors/  AuditFieldsInterceptor.cs
    Integrations/
      WebPush/  Abstractions/IWebPushSender.cs   WebPushSender.cs
      Qr/       Abstractions/IQrRenderer.cs      QrCoderRenderer.cs
      Images/   Abstractions/IImageNormalizer.cs SkiaImageNormalizer.cs
    Identity/      IdentitySetup.cs
    Migrations/
    Seed/          AdminBootstrapper.cs
    Startup.cs
  Qubell.Shared/
    Common/        ServiceResult.cs, ResponseModel.cs, PagedResponse.cs, PaginationRequest.cs, ErrorCodes.cs, ErrorType.cs
    Constants/     ReservedSubdomains.cs, ClaimNames.cs, PolicyNames.cs
    Events/        OrderReadyPayload.cs (outbox payload)
    Utilities/     SecureToken.cs, Sha256.cs, SlugRules.cs, CsvWriter.cs
    Resources/     PushTexts.ar.resx, PushTexts.en.resx
  Workers/
    Qubell.NotificationWorker/  Workers/OutboxWorker.cs, Services/OutboxListener.cs, Program.cs, appsettings.json
    Qubell.MaintenanceWorker/   Jobs/CleanupJob.cs, Program.cs, appsettings.json
  Tools/
    Qubell.Migrator/            Program.cs, appsettings.json
tests/
  Qubell.UnitTests/  Qubell.IntegrationTests/  Qubell.ArchitectureTests/  Qubell.TestSupport/
```

### 3.3 Rules per layer

**API**
- Controllers inherit `BaseApiController` (route `api/v{version:apiVersion}/[controller]`). Each action calls one service method and returns through `ApiResponse(result)`.
- Controllers contain no business logic, no DbContext, and no Models.
- Controllers are grouped by who uses them: `Admin/`, `Owner/`, `Counter/`, `Guest/`, `Public/`.
- Code that needs HTTP or SignalR lives in `API/Services/`: the current user, the current tenant (restaurant), and order signals.

**Application**
- One service plus one interface per feature. The interface goes in `Services/Abstractions/`, and services are registered as scoped.
- A service method runs the whole use case:
  1. Validate the input.
  2. Check access.
  3. Load data through repositories.
  4. Apply the business rules.
  5. Call `unitOfWork.CommitAsync()` once.
  6. Send the real-time signals.
- DTOs live in `ApiModels/<Feature>Dtos/`, one class per file, named `XxxRequest` or `XxxResponse`. Models are never returned.
- Mapping goes in `Mappers/` (Mapperly, generated at compile time).
- Services return `ServiceResult<T>` with an `ErrorType` and an `ErrorCode`. They throw only for unexpected errors.

**Infrastructure**
- Models live in `Models/` and `Models/Enums/`, and inherit `EntityBase`.
- One `IEntityTypeConfiguration<T>` class per model, in `Context/Configurations/`.
- Repositories:
  - The interface goes in `Repositories/Abstractions/`, the implementation next to it, built on a generic `Repository<T>` base.
  - They never call `SaveChanges`.
  - Reads use `AsNoTracking()` and project straight to DTOs.
  - Every method is scoped to a restaurant or branch.
- Each external integration (Web Push, QR, images) goes in `Integrations/<Name>/`, with its interface in an `Abstractions/` folder.

**Shared:** common result types, constants, utilities, outbox payloads, and the Arabic and English push texts.

### 3.4 Conventions

- Every I/O method is async and takes a `CancellationToken`.
- Get the time from `TimeProvider`, and store only UTC `DateTimeOffset`. Never use `DateTime.Now`.
- Nullable reference types on, warnings treated as errors, file-scoped namespaces, primary constructors for dependency injection.
- **Config:** Options classes validated at startup (`ValidateOnStart`). Secrets go only in user-secrets for development and in `.env` on the server.
- **Logging:** structured logs with Serilog. Never log passwords, tokens, guest links, push endpoints, or request bodies.

```xml
<!-- Directory.Build.props -->
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <AnalysisLevel>latest-recommended</AnalysisLevel>
    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
  </PropertyGroup>
</Project>
```

```json
// global.json
{ "sdk": { "version": "10.0.403", "rollForward": "latestPatch" } }
```

## 4. Database

### 4.1 Rules

- PostgreSQL 18 with EF Core code-first and snake_case names (EFCore.NamingConventions).
- **Ids:**
  - `uuid`, created in the app with `Guid.CreateVersion7()`. These are time-ordered, which keeps indexes efficient.
  - Log and event tables use a `bigint` identity column instead.
- **Times:**
  - Stored as `timestamptz`, always UTC.
  - Each restaurant has an IANA `time_zone`, used only for display and reports.
- **Enums** are stored as text, with CHECK constraints listing the allowed values.
- **`EntityBase`** has `id`, `created_at`, and `updated_at`. An interceptor fills in the timestamps.
- **Tenant scoping:** every restaurant-owned table has `restaurant_id` (plus `branch_id` where it applies). A global query filter limits queries to the current restaurant, and admin queries opt out explicitly.
- **Concurrency:** `orders.revision` is the concurrency token.
  - It goes up by 1 on every change, and clients get it too.
  - A request with a stale revision gets a 409 Conflict.
- **Numbering lock:** creating an order or resetting numbering locks the branch's row in `branch_counters` (`SELECT … FOR UPDATE`), so two orders can never get the same number.
- **Guest tokens** are stored only as SHA-256 hashes.
- **Archiving:** only restaurants and branches are archived (`archived_at`). Nothing else uses soft delete.
- **Reports** use one SQL aggregate query (`percentile_cont`) through `Database.SqlQuery<T>`.

### 4.2 Tables

| Table | Purpose | Main columns |
|---|---|---|
| `users` | Identity users (admin, owner, branch) | id, kind, user_name (unique), email, password_hash, security_stamp, lockout_end, access_failed_count, two_factor_enabled, display_name, disabled_at |
| `user_tokens` | Identity: admin two-factor key, recovery codes | user_id, login_provider, name, value |
| `user_sessions` | Revocable logins | id, user_id, created_at, last_seen_at, expires_at, revoked_at |
| `restaurants` | Tenants | id, name, slug (unique), primary_color, secondary_color, time_zone, default_language, archived_at |
| `restaurant_owners` | Owner ↔ restaurant | restaurant_id + user_id (primary key) |
| `restaurant_logos` | Processed logo | restaurant_id (primary key), content (bytea), content_type, width, height, sha256 |
| `branches` | Branches | id, restaurant_id, name, review_url, social_url, archived_at |
| `branch_accounts` | A branch's shared login | branch_id (primary key), user_id (unique), login_name, password_rotated_at |
| `branch_counters` | Numbering per branch | branch_id (primary key), run, last_number, queue_revision |
| `orders` | Orders | id, restaurant_id, branch_id, run, number, status, revision, queue_sequence, creation_request_id, created_at, ready_at, collected_at, cancelled_at |
| `order_events` | Append-only history | id (bigint), order_id, restaurant_id, branch_id, type, from_status, to_status, order_revision, actor, created_at |
| `guest_links` | QR links | id, order_id, token_hash (unique), created_at, expires_at, revoked_at |
| `push_subscriptions` | Push address per order | id, order_id, guest_link_id, restaurant_id, branch_id, endpoint, p256dh, auth, language, expires_at |
| `notification_outbox` | Pending alerts | id, restaurant_id, branch_id, order_id, order_revision, topic, payload (jsonb), status, attempts, available_at, locked_until, processed_at, last_error |
| `push_deliveries` | Result per device | id (bigint), outbox_id, subscription_id, status, attempts, push_status_code, last_error |
| `login_throttles` | Failed-login counters | key (primary key, hashed), failures, window_started_at, locked_until |
| `admin_audit_logs` | Who changed what | id (bigint), actor_user_id, action, entity_type, entity_id, data (jsonb), created_at |
| `data_protection_keys` | Cookie encryption keys | id, friendly_name, xml |

Identity's claims and logins tables exist but aren't used. There is no roles table; the `kind` column replaces roles.

### 4.3 Constraints and indexes

- **`restaurants.slug`:**
  - Unique and lowercase.
  - Must match `^[a-z0-9][a-z0-9-]{1,38}[a-z0-9]$`.
  - Reserved names are blocked by the validator.
  - Treat the slug as permanent once QR codes are printed.
- **`orders`:**
  - Unique `(branch_id, run, number)`.
  - Unique `(branch_id, creation_request_id)`, so a repeated create request doesn't make a second order.
  - A partial index `(branch_id, queue_sequence)` where status is preparing or ready, for the counter screen.
  - A partial index `(branch_id, created_at DESC)` where status is collected or cancelled, for history.
  - An index `(restaurant_id, created_at)` for reports.
  - A CHECK that each status's timestamps are consistent.
- **`order_events`:** indexes `(order_id, id)` and `(restaurant_id, created_at)`.
- **`notification_outbox`:** a partial index `(available_at)` where status is pending.
- **`push_subscriptions`:** unique `(order_id, endpoint)`.
- **Branch logins:**
  - Stored internally as `{slug}.{login}`, so the user name stays unique across all restaurants.
  - Staff type only the short login on their restaurant's subdomain.
- **Foreign keys:** `Restrict` by default. `Cascade` only for child rows the parent owns: logo, guest links, and push subscriptions.

### 4.4 Migrations and database roles

- **Process:**
  - Give migrations meaningful names.
  - Review the SQL (`dotnet ef migrations script`).
  - Never edit a migration that has already been applied.
- **Backward compatibility:** each migration must work with the previous release. Make changes in steps: add, backfill, switch over, and remove in a later release.
- **Who applies them:** only `Qubell.Migrator`, before the new API and workers start. Never the running app.
- **Two database roles:**
  - `qubell_owner` runs migrations.
  - `qubell_app` can only read and write data, with no schema changes.

  Both are created by `deploy/postgres/init.sql`.
- **Existing data:** decide between a fresh start and a one-time import tool (`Tools/Qubell.DataImport`) from the current database.

## 5. API design

- Routes under `/api/v1/...` (Asp.Versioning), camelCase JSON, enums as strings.
- **One response shape for everything:**

```json
{ "isSuccess": true,  "data": { }, "error": null, "traceId": "..." }
{ "isSuccess": false, "data": null, "error": { "code": "order.stale_revision", "message": "...", "fields": { "number": ["required"] } }, "traceId": "..." }
```

- **Status codes:**
  - 200/201 for success.
  - 400 for validation errors.
  - 401 when not signed in, 403 when not allowed.
  - 404 for missing items, including another restaurant's data.
  - 409 for a stale revision.
  - 429 when rate-limited.
- **Error codes** follow `area.reason`, and the frontend translates them into Arabic or English.
- **Unexpected errors** go through one global `IExceptionHandler`. It returns a generic message plus the trace id; the details only go to the logs.
- **Writes** require the antiforgery header and a same-origin request. Creating an order also sends an idempotency key.
- **OpenAPI:**
  - The OpenAPI document is generated at build time to `openapi/v1.json`, and the web app generates its TypeScript types from it.
  - The Scalar docs page is shown only in Development and Staging.

| Area | Host | Endpoints (under `/api/v1`) |
|---|---|---|
| Auth | any | `POST /auth/login`, `POST /auth/logout`, `GET /auth/me` |
| Public | restaurant | `GET /public/tenants/{slug}/branding`, `GET /public/logos/{restaurantId}/{hash}` |
| Admin | admin | owners (list, create, reset password, disable), restaurants (list, create, update, archive), branches (create, archive, restore, reset password) |
| Owner | restaurant | `GET /owner/restaurant`, `PUT /owner/branding`, `PUT /owner/logo`, `GET /owner/branches`, `PUT /owner/branches/{id}/review-url`, `POST /owner/branches/{id}/reset-password`, `GET /owner/orders`, `GET /owner/reports`, `GET /owner/reports.csv` |
| Counter | restaurant | `GET /counter/orders/active`, `GET /counter/orders/history`, `POST /counter/orders`, `POST /counter/orders/{id}/ready` · `/undo-ready` · `/collect` · `/undo-collect` · `/cancel`, `GET /counter/orders/{id}/qr`, `POST /counter/runs/reset` |
| Guest | restaurant | `GET /guest/orders/{token}`, `POST /guest/orders/{token}/push-subscriptions`, `DELETE /guest/orders/{token}/push-subscriptions/{id}` |
| Health | any | `GET /health` |
| Hub | restaurant | `/hubs/orders` |

Every status-change request includes the order's current `revision`.

## 6. Auth and restaurants (multi-tenancy)

| Host | What's there | Who uses it |
|---|---|---|
| `qubell.store` | Landing page | Public |
| `www.qubell.store` | Redirects to `qubell.store` | — |
| `admin.qubell.store` | Admin console | Admin |
| `{slug}.qubell.store` | `/counter`, `/owner`, `/o/{token}` | Branch, Owner, Guest |

Staging is identical on `qubell-stg.com`; the only config difference is `App__RootDomain`.

**Finding the restaurant**
- `TenantResolutionMiddleware` reads the host and removes the root domain. Then:
  - the apex or `www` means no restaurant (landing page);
  - `admin` means the admin area;
  - a reserved name returns 404;
  - otherwise it looks up the slug, cached for 60 seconds, and returns 404 if the restaurant doesn't exist or is archived.
- `[AdminHostOnly]` and `[TenantHostOnly]` filters guard the controllers.
- `ICurrentTenant` gives the restaurant id to repositories and query filters.

**Logins and sessions**
- **Identity:** ASP.NET Core Identity (`IdentityUserContext<AppUser, Guid>`) handles password hashing and lockout. Admin login uses email and password only (user decision, 2026-11-09). There's no roles table; the `kind` column says Admin, Owner, or Branch.
- **Cookie:** `__Host-qubell`, HttpOnly, Secure, SameSite=Strict, and tied to one host, so each subdomain has its own login. An owner of two restaurants signs in on each one.
- **Sessions:**
  - The cookie holds a session id, and every request checks it against `user_sessions`.
  - A password reset, disabling an account, or archiving a branch revokes the matching sessions.
  - Suggested lifetimes: branch 30 days, owner 7 days, admin 8 hours with two-factor login.
- **Who can sign in where:**
  - On a restaurant host, a user must belong to that restaurant: an owner of it, or one of its branch accounts.
  - Admins sign in only on the admin host.
- **Login protection:**
  - Failed logins always show the same "Invalid login" message.
  - Identity lockout, plus `login_throttles` per login name, plus a per-IP rate limit.
- **Staff passwords** for owners and branch accounts need at least 8 characters with upper case, lower case, a digit and a symbol. Generated passwords stay 12 characters. The platform administrator bootstrap stays at 12 characters.
- **Generated passwords** are shown once and never logged.
- **Policies:** `Admin`, `Owner`, `Branch`. Services also check ownership (the owner owns this restaurant; the branch belongs to it).
- **Antiforgery:** the API sets an `XSRF-TOKEN` cookie, and the frontend sends `X-XSRF-TOKEN` on every write, together with the same-origin check.
- **Guests:**
  - A random 32-byte token in `/o/{token}`; only its SHA-256 hash is stored.
  - It expires 24 hours after creation and is revoked if the order is cancelled.
  - The order must belong to the current host's restaurant, or the request gets a 404.
- **Security headers:** CSP, HSTS, `nosniff`, Referrer-Policy, Permissions-Policy, and `frame-ancestors 'none'`.
- **Data Protection keys** are stored in the database and encrypted with a certificate. The API and workers share them.

## 7. Real-time and notifications

**SignalR**
- **Hub and groups:** the hub is `/hubs/orders`. Counters join `branch:{id}`; guests join `order:{id}` using their token.
- **Signals:** after each commit, the server sends a tiny "changed" message (order id and revision), and the client reloads the data from the API. Ignore any message with an older revision.
- **Reliability:** automatic reconnect, plus a polling safety net (counter every 5 seconds, guest every 15 seconds).

**Guest alert**
- **The "Follow my order" tap** does three things: unlocks sound, asks for notification permission, and subscribes to push. None of this ever starts on page load.
- **On READY:**
  - A guest page with Follow enabled loops the Ready buzzer, including while the tab is in the background and the browser allows it to run.
  - The worker sends a Web Push:
    - title: the restaurant name;
    - body: "Order #42 is ready", in the guest's language;
    - icon: the restaurant logo;
    - badge: the Qubell one-color badge;
    - tag: the order id, so retries don't duplicate;
    - clicking it opens `/o/{token}`.
- **Background audio is required.** The Follow tap plays a short confirmation buzz and starts the separate, unmuted 30 Hz `keep-awake.wav` loop. Keep the loop and background order polling active while the guest follows the order. Release audio when the guest stops following, the order is collected or cancelled, or the page unmounts. Verify changes to guest audio, Follow, or polling with the [phone regression check](RUNBOOK.md#ready-buzzer-and-staff-branding).
- **When the order is collected or cancelled,** its push subscriptions are deleted.
- **VAPID keys** are generated once per environment and kept. Changing them breaks every existing subscription.

## 8. Workers

**`Qubell.NotificationWorker`**
1. **Saving READY:** in one transaction, READY saves the order change, the event, and an outbox row, and calls `pg_notify('outbox')`. Postgres only delivers the notify when the transaction commits.
2. **Claiming rows:** the worker listens for that notify, with a 15-second polling fallback. It claims rows with `FOR UPDATE SKIP LOCKED`.
3. **Re-checking the order:** before sending, it confirms the order is still READY with the same revision. If not, the row is marked expired.
4. **Sending:** it sends the push, records `push_deliveries`, and deletes subscriptions the push service reports as gone (404 or 410).
5. **Retrying:** exponential backoff (5s, 15s, 45s), up to 5 attempts. Any alert older than 10 minutes expires.

**`Qubell.MaintenanceWorker`:** runs hourly on a `PeriodicTimer`. It deletes:
- old push deliveries (older than 7 days);
- expired subscriptions and guest links;
- expired sessions and old throttle rows;
- processed outbox rows.

**`Qubell.Migrator`:** runs once per deploy. It applies migrations, creates the first admin from `Admin__Email` and `Admin__Password` if no admin exists (with an advisory lock), and exits.

All workers create a new scope per loop, shut down cleanly, and run with `restart: unless-stopped`.

## 9. Frontend (Next.js)

### 9.1 How it runs

- **Container:** the Next.js App Router app lives in `web/` with `output: "standalone"` and runs as its own container.
- **Same address as the API:** Caddy sends `/api/*` and `/hubs/*` to .NET and everything else to Next, so there's no CORS and cookies just work.
- **Next is UI only:**
  - No business logic and no database access.
  - No Route Handlers or Server Actions for data.
  - All data comes from the .NET API.
- **Host routing:** `proxy.ts` (Next 16's replacement for `middleware.ts`) reads the host and rewrites internally:
  - the apex → `(marketing)`;
  - `admin.` → `/admin`;
  - `{slug}.` → `/t/[tenant]`.

  The browser never sees `/t/...`.
- **Server vs client rendering:**
  - Server Components only render public parts: the landing page, the tenant layout's branding, and the guest page shell.
  - Signed-in pages are Client Components using TanStack Query against `/api`.
- **Images:** set `images.unoptimized: true`, since the API already processes logos. That means no native modules, which keeps ARM builds simple.

### 9.2 Structure

```
web/
  proxy.ts  next.config.ts  package.json  pnpm-lock.yaml  tsconfig.json  eslint.config.mjs
  public/     sw.js  sounds/  icons/
  src/
    app/
      (marketing)/page.tsx
      admin/                      login, owners, restaurants, branches
      t/[tenant]/
        layout.tsx                branding (server), colors, dir
        o/[token]/page.tsx        guest order page
        counter/                  login, active orders, history
        owner/                    login, orders, reports, branding, branches
      layout.tsx  not-found.tsx  error.tsx
    features/  guest/  counter/  owner/  admin/  auth/     each: components/ hooks/ api/ schemas/
    shared/
      api/      client.ts (openapi-fetch + XSRF + error mapping), schema.d.ts (generated), signalr.ts
      ui/       shadcn components
      hooks/  lib/  config/
    i18n/       request.ts, messages/ar.json, messages/en.json
    styles/     globals.css (Tailwind + design tokens)
```

### 9.3 Rules

- **TypeScript:** strict mode with no `any`. API types are always generated (`pnpm api:types`).
- **Server data:** TanStack Query, with query keys per feature. SignalR messages trigger a refresh of the affected queries.
- **Forms:** react-hook-form with zod. The API's field errors are shown on the form.
- **Languages:**
  - next-intl with no locale in the URL, so QR links never change.
  - Arabic by default, with the choice saved in a cookie.
  - `<html lang dir>` set per language, and Tailwind logical classes (`ms-`, `pe-`, `start-`) so layouts flip correctly.
- **Styling:**
  - Tailwind CSS 4 with CSS-variable design tokens.
  - Restaurant colors are set as variables in the tenant layout.
  - Light interface with readable restaurant colours.
  - shadcn/ui components (accessible, built on Radix) and lucide-react icons.
- **Guest page:** small and fast on cheap phones; everything else is lazy-loaded.
- **Audio:** one module owns separate HTML audio elements for the Ready buzzer and the keep-awake loop. The Follow tap starts both, and Web Audio provides a fallback for the buzzer.
- **Service worker:** `public/sw.js`, written by hand, handles only `push` and `notificationclick`, and shows only validated fields.
- **Security:** no secrets in `NEXT_PUBLIC_*` variables, and a CSP nonce set in `proxy.ts`.
- **Accessibility:** semantic HTML, keyboard support, visible focus, and good contrast across restaurant palettes.

## 10. Testing and quality

- **Backend unit tests** (xUnit v3, Shouldly, NSubstitute): services, validators, mappers, and utilities. Time-based logic uses `FakeTimeProvider`.
- **Backend integration tests** (WebApplicationFactory, Testcontainers with Postgres 18, Respawn):
  - every endpoint;
  - cross-tenant: restaurant A can never see restaurant B;
  - two cashiers changing the same order get a 409;
  - parallel order creation never duplicates a number;
  - the outbox flow.
- **Architecture tests** (plain reflection):
  - controllers never use the DbContext or Models;
  - Application has no HTTP types;
  - Infrastructure doesn't reference Application.
- **Frontend tests:**
  - Vitest, Testing Library, and MSW for components and hooks.
  - Playwright with axe for the full journeys (guest, counter, owner, admin), in Arabic and English at phone width.
- **Every bug fix adds a regression test.**
- **Quality gates:** `dotnet build -warnaserror`, `dotnet format --verify-no-changes`, `pnpm lint`, `pnpm typecheck`, and all tests green.

## 11. Exact versions (checked Oct 30, 2026)

**Backend**

| Item | Version |
|---|---|
| .NET SDK (`global.json`, `rollForward: latestPatch`) | 10.0.403 |
| .NET / ASP.NET Core runtime (LTS until Nov 2028) | 10.0.16 |
| Microsoft.EntityFrameworkCore, .Design | 10.0.16 |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.3 |
| EFCore.NamingConventions | 10.0.1 |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 10.0.16 |
| Microsoft.AspNetCore.DataProtection.EntityFrameworkCore | 10.0.16 |
| Microsoft.AspNetCore.OpenApi, Microsoft.Extensions.ApiDescription.Server | 10.0.16 |
| Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore | 10.0.16 |
| Scalar.AspNetCore | 2.18.6 |
| Asp.Versioning.Mvc | 10.2.1 |
| FluentValidation, .DependencyInjectionExtensions | 12.2.0 |
| Riok.Mapperly | 4.3.1 |
| Serilog.AspNetCore | 10.0.0 |
| Lib.Net.Http.WebPush | 3.3.1 |
| QRCoder | 1.8.1 |
| SkiaSharp, SkiaSharp.NativeAssets.Linux.NoDependencies | 4.154.0 |
| xunit.v3 | 4.0.2 |
| Shouldly | 4.3.0 |
| NSubstitute | 6.2.0 |
| Testcontainers.PostgreSql | 4.16.0 |
| Respawn | 7.0.0 |
| Microsoft.AspNetCore.Mvc.Testing, Microsoft.AspNetCore.SignalR.Client | 10.0.16 |
| Microsoft.Extensions.TimeProvider.Testing | 10.11.0 |

**Frontend.** Pin exact versions in `package.json` (no `^`), and add `"packageManager": "pnpm@12.16.1"` and `"engines": { "node": "26.x" }`.

| Item | Version |
|---|---|
| Node.js (LTS since Oct 28, 2026) | 26.13.0 |
| pnpm | 12.16.1 |
| next, eslint-config-next | 16.4.3 |
| react, react-dom | 19.3.1 |
| typescript | 6.0.3 (7.0 exists, but typescript-eslint and Next's type checking still target the 6.x API; upgrade later) |
| tailwindcss | 4.3.3 |
| shadcn (CLI) | 4.23.0 |
| lucide-react | 1.65.0 |
| @tanstack/react-query, -devtools, @tanstack/eslint-plugin-query | 5.105.0 |
| next-intl | 4.14.9 |
| react-hook-form | 7.91.0 |
| zod | 4.6.7 |
| @hookform/resolvers | 6.0.2 |
| @microsoft/signalr | 10.0.11 |
| openapi-typescript | 7.13.0 |
| openapi-fetch | 0.17.0 |
| eslint | 10.13.0 |
| typescript-eslint | 8.72.1 |
| prettier | 3.9.10 |
| vitest | 5.0.5 |
| @testing-library/react | 16.3.3 |
| @testing-library/jest-dom | 7.0.1 |
| jsdom | 30.1.3 |
| msw | 3.0.3 |
| @playwright/test | 1.64.1 |
| @axe-core/playwright | 4.14.0 |
| @types/react | 19.3.0 |
| @types/node | 26.6.6 |

**Container images and server**

| Item | Version |
|---|---|
| PostgreSQL | `postgres:18.6-alpine` |
| Caddy | `caddy:2.11.7-alpine` |
| .NET SDK image | `mcr.microsoft.com/dotnet/sdk:10.0.403-noble` |
| .NET runtime image | `mcr.microsoft.com/dotnet/aspnet:10.0.14-noble-chiseled-extra` (non-root; "extra" includes ICU and time zones, needed for Arabic and IANA zones) |
| Node image | `node:26.13.0-alpine` |
| Backups | `rclone/rclone:1.75.2` |
| Server OS | Ubuntu 24.04 LTS (ARM64) |

**GitHub Actions:** actions/checkout v7.0.1, actions/setup-dotnet v6.0.0, actions/setup-node v7.1.0, pnpm/action-setup v6.1.0, docker/setup-qemu-action v4.4.0, docker/setup-buildx-action v4.4.1, docker/login-action v4.7.0, docker/build-push-action v7.4.0.

## 12. Domains, environments, email

| | Production | Staging |
|---|---|---|
| Domain | `qubell.store`: Hostinger, 3 years, $29.99 + $0.60 (renews at $54.99/year) | `qubell-stg.com`: 3 years, at the cheapest `.com` registrar |
| Git branch | `production` | `staging` |
| Landing page | `qubell.store` | `qubell-stg.com` |
| Admin | `admin.qubell.store` | `admin.qubell-stg.com` |
| Restaurants | `{slug}.qubell.store` | `{slug}.qubell-stg.com` |
| Mailbox | `info@qubell.store`: Hostinger Starter Business, 48 months, $18.72, plus aliases | None |
| Access | Public | Cloudflare Access (team only), plus `noindex` |
| Server | Oracle VM `qubell-prod` | Oracle VM `qubell-stg` |
| Database | Its own Postgres, real data | Its own Postgres, test data only |

**Domain checklist**
- Skip Domain Shield.
- Turn on auto-renew, registrar lock, WHOIS privacy, and two-factor login on the registrar account.
- Set a reminder at 2 years and 9 months.

**Email**
- In Cloudflare DNS, add the MX, SPF, DKIM, and DMARC records exactly as Hostinger's hPanel shows them.
- Start DMARC at `p=none`, then switch to `p=quarantine` after a month of clean reports.

## 13. Hosting setup, step by step

### 13.1 Cloudflare (both domains, Free plan)

1. Add the site, then change the nameservers at the registrar to Cloudflare's.
2. **DNS** (proxied, orange cloud):
   - `A @ → server IP`
   - `A * → server IP`

   Email records stay DNS-only (grey cloud).
3. **SSL/TLS:**
   - Set the mode to Full (strict).
   - Under Origin Server, create an Origin Certificate for the domain and `*.domain`, valid 15 years, and save the certificate and key on the server.
4. **HTTPS settings:**
   - Turn on Always Use HTTPS.
   - Set minimum TLS to 1.2.
   - Turn on HSTS only after everything works.
5. **Traffic:** WebSockets are on by default. Add a Cache Rule that bypasses the cache for `/api/*` and `/hubs/*`.
6. **Staging only:** in Zero Trust → Access, create an application for `qubell-stg.com` and `*.qubell-stg.com` that allows only your team's emails (one-time PIN login).
7. **Backups bucket:**
   - Create an R2 bucket `qubell-backups` with `prod/` and `stg/` folders.
   - Add a lifecycle rule that deletes objects after 30 days.
   - Create an API token limited to that bucket.

### 13.2 Oracle Cloud

1. **Sign up and pick the home region:** UAE East (Dubai) or Saudi Arabia West (Jeddah). Free resources exist only in the home region, and it can't be changed later.
2. **Upgrade to Pay-As-You-Go:** this stops idle-server reclamation and still costs $0 within the free limits. Add a $1 budget alert.
3. **Network:**
   - Create a VCN with a public subnet.
   - In the security list, allow TCP 443 only from Cloudflare's IP ranges (cloudflare.com/ips) and TCP 22 only from your own IP.
4. **Servers:** create two `VM.Standard.A1.Flex` instances with Ubuntu 24.04 (ARM64). Together they use exactly the free limit.
   - `qubell-prod`: 3 OCPU, 18 GB RAM, 100 GB disk.
   - `qubell-stg`: 1 OCPU, 6 GB RAM, 50 GB disk.

### 13.3 Each server

1. **SSH:** key login only, password login disabled, and a `deploy` user.
2. **Open port 443 in the OS firewall:** Oracle's Ubuntu image blocks it with its own iptables rules. Add an ACCEPT rule for TCP 443 and save it with `netfilter-persistent save`.
3. **System:** turn on `unattended-upgrades` and set the server time zone to UTC.
4. **Docker:** install Docker Engine and the compose plugin from Docker's official apt repo, and add `deploy` to the `docker` group.
5. **Deploy runner:** install a GitHub self-hosted runner as the `deploy` user, labeled `qubell-prod` or `qubell-stg` (section 14). It connects out to GitHub, so no inbound SSH from GitHub is needed.
6. **Files:** create `/opt/qubell/` containing `docker-compose.yml`, `Caddyfile`, `.env` (chmod 600), `certs/`, `backups/`, and `scripts/`.
7. **Logs:** set Docker log rotation to `max-size 10m` and `max-file 5`.

### 13.4 Containers (`deploy/docker-compose.yml`)

| Service | Image | Notes |
|---|---|---|
| `caddy` | `caddy:2.11.7-alpine` | The only public port (443); uses the Origin certificate |
| `web` | `ghcr.io/<owner>/qubell-web:${TAG}` | Next.js, port 3000 |
| `api` | `ghcr.io/<owner>/qubell-api:${TAG}` | Port 8080 |
| `notification-worker` | `ghcr.io/<owner>/qubell-notification-worker:${TAG}` | |
| `maintenance-worker` | `ghcr.io/<owner>/qubell-maintenance-worker:${TAG}` | |
| `migrator` | `ghcr.io/<owner>/qubell-migrator:${TAG}` | Runs once per deploy, then exits |
| `postgres` | `postgres:18.6-alpine` | Internal network only, `pgdata` volume, `init.sql` creates the roles |

```
# deploy/Caddyfile
{
  servers {
    trusted_proxies static <Cloudflare IP ranges>
    client_ip_headers CF-Connecting-IP
  }
}
www.{$ROOT_DOMAIN} {
  tls /certs/origin.pem /certs/origin.key
  redir https://{$ROOT_DOMAIN}{uri} permanent
}
{$ROOT_DOMAIN}, *.{$ROOT_DOMAIN} {
  tls /certs/origin.pem /certs/origin.key
  encode zstd gzip
  @backend path /api/* /hubs/* /health
  reverse_proxy @backend api:8080
  reverse_proxy web:3000
}
```

**Dockerfile rules**
- **.NET images (API, workers, migrator):**
  - Build stage: `sdk:10.0.403-noble` with `--platform=$BUILDPLATFORM`, running `dotnet publish -a $TARGETARCH`. This cross-compiles for ARM quickly on GitHub's normal runners.
  - Runtime stage: `aspnet:10.0.14-noble-chiseled-extra`, running as non-root.
- **Web image:**
  - Build on `node:26.13.0-alpine` with `--platform=$BUILDPLATFORM`. Install pnpm with `npm i -g pnpm@12.16.1`, because Node 26 no longer ships Corepack.
  - Copy `.next/standalone`, `.next/static`, and `public` into a `node:26.13.0-alpine` runtime image that runs as the `node` user.
- **All images are built for `linux/arm64`,** because Oracle A1 servers are ARM.

### 13.5 Secrets (`/opt/qubell/.env`, one file per environment)

```
ROOT_DOMAIN=qubell.store
TAG=                                   # set by deploy
POSTGRES_PASSWORD=                     # superuser, used only on first start
ConnectionStrings__Qubell=Host=postgres;Database=qubell;Username=qubell_app;Password=...
ConnectionStrings__QubellMigrations=Host=postgres;Database=qubell;Username=qubell_owner;Password=...
App__RootDomain=qubell.store
DataProtection__CertificateBase64=
DataProtection__CertificatePassword=
WebPush__PublicKey=
WebPush__PrivateKey=
WebPush__Subject=mailto:info@qubell.store
Admin__Email=                          # migrator only; remove after the first admin exists
Admin__Password=
```

- **Repo:** never commit `.env`. The repo has a `.env.example` with names only.
- **Copies:** keep a copy of each `.env`, the Origin certificate, the Data Protection certificate, and the VAPID keys in a password manager (Bitwarden Free).
- **What breaks if lost or changed:** losing the Data Protection certificate signs everyone out, and changing the VAPID keys breaks existing push subscriptions.

## 14. CI/CD and branches

| Branch | Purpose | Deploys to |
|---|---|---|
| `feature/*`, `fix/*` | Daily work, branched from `main` | — |
| `main` | Integration; always green | — |
| `staging` | Release candidate | Staging, automatically on merge |
| `production` | Live | Production, automatically on merge, plus a release tag |

**Flow**
1. Feature branch → PR → `main`.
2. When ready: PR `main` → `staging`. It deploys, and you test on real phones.
3. PR `staging` → `production`. It deploys and creates a tag such as `v2026.11.0`.

**Hotfix:** branch from `production` → PR into `production` → then merge `production` back into `staging` and `main`.

**Merge rules**
- Squash-merge into `main`.
- Use normal merge commits for `main` → `staging` → `production`.
- Only merge through PRs. GitHub Free can't enforce branch protection on private repos, so treat this as a team rule, or upgrade GitHub to enforce it.

**`ci.yml`** runs on every PR and every push to `main`:
1. **Backend:**
   1. Restore.
   2. `build -warnaserror`.
   3. `format --verify-no-changes`.
   4. Unit tests.
   5. Integration tests (Testcontainers; Docker is available on GitHub's runners).
2. **API contract check:** export the OpenAPI document and regenerate the TypeScript types. Fail if `schema.d.ts` differs from what's committed.
3. **Frontend:**
   1. `pnpm install --frozen-lockfile`.
   2. Lint.
   3. Typecheck.
   4. Vitest.
   5. `next build`.
4. **E2E:** Playwright runs on PRs into `staging` and `production`, against a CI compose stack.

**`deploy.yml`** runs on a push to `staging` or `production`, or manually with a commit SHA for rollback:
1. **Build job** (GitHub-hosted runner): build the 6 images for `linux/arm64` with buildx, and push them to GHCR tagged with the commit SHA.
2. **Deploy job** (the self-hosted runner on the matching server): log in to GHCR with `GITHUB_TOKEN`, then run `scripts/deploy.sh <sha>`:
   1. `docker compose pull`.
   2. `docker compose run --rm migrator`. If it fails, stop; the old version keeps running.
   3. `docker compose up -d`.
   4. Check `/health` for 60 seconds. If it fails, redeploy the previous tag.
3. **Production only:** create the GitHub release and tag.

**Other rules**
- Set `concurrency: deploy-<env>` so two deploys never overlap.
- After each deploy, run `docker image prune`. Delete untagged GHCR images older than 30 days.
- Check GitHub's current free limits for private repos (Actions minutes and GHCR storage). The deploy jobs run on your own servers, so they don't use Actions minutes.

## 15. Operations

- **Backups:**
  - Every night at 03:00, run `pg_dump -Fc` into `/opt/qubell/backups` (keep 7 local copies), then rclone it to R2 (`prod/` or `stg/`, deleted after 30 days).
  - Once a month, restore the latest backup into a temporary database, check it, and drop it.
- **Monitoring (free):**
  - UptimeRobot checks `qubell.store` and `admin.qubell.store/health` every 5 minutes and alerts you by email or Telegram.
  - Logs are available with `docker compose logs`.
  - Sentry's free plan is optional, for error tracking.
- **Updates:**
  - Security updates for the OS are automatic.
  - Once a month, open a PR that bumps patch versions (NuGet, npm, images) and send it through staging, then production.
- **Rollback:** run the deploy workflow manually with the previous SHA. This works because migrations are backward compatible.
- **Later, not now:** more than one API instance would need a SignalR backplane (Redis).

## 16. Order of work, and rules for the AI

| Phase | Work | Done when |
|---|---|---|
| 1. Skeleton | Repo layout, `Qubell.slnx`, all projects, `Directory.Build.props`, `Directory.Packages.props` (section 11), `.editorconfig`, `AGENTS.md`, `ci.yml` | The empty solution builds and CI is green |
| 2. Database | Models, configurations, initial migration, Migrator, `init.sql` roles | The migration applies to Postgres 18 and constraint tests pass |
| 3. Application + API | Port business rules from pager.Net feature by feature: accounts → restaurants and branches → orders → guest → reports. Each feature gets DTOs, validators, service, repository, controller, and tests | All endpoint tests pass, including cross-tenant tests |
| 4. Real-time + workers | Hub, signals, outbox, NotificationWorker, MaintenanceWorker | READY → push works end to end in tests |
| 5. Frontend | Next.js setup, API client, i18n, theme; then pages in order: guest → counter → owner → admin → landing | Playwright journeys pass in Arabic and English at phone width |
| 6. Setup | Domains, Cloudflare, Oracle servers, compose, `deploy.yml`; deploy staging | Staging works on a real Android phone (push) and a real iPhone (sound) |
| 7. Go live | Production deploy, first admin, restaurants, backups checked, UptimeRobot on, remove the `Admin__` secrets, turn off the old Render service | Restaurants are live |

**Rules for the AI (put these in `AGENTS.md`)**
- Follow this plan's structure exactly: one class per file, and interfaces in `Abstractions/` folders.
- Use pager.Net only as the source of business rules. Don't copy its structure, Razor Pages, email, pairing codes, or reminders.
- Controllers contain no logic. Services hold all rules. Repositories only access data, always scoped to a restaurant or branch.
- Every new endpoint comes with a validator, service tests, an integration test, and a cross-tenant test.
- No new packages without approval. Exact versions only, in `Directory.Packages.props` or `package.json`.
- Async with `CancellationToken`, `TimeProvider` for time, UTC only, and never `DateTime.Now`.
- Never log secrets, tokens, guest links, or push endpoints.
- Migrations must be named, reviewed, and backward compatible.
- Update `ARCHITECTURE.md`, `DECISIONS.md`, and `RUNBOOK.md` with every change.

## 17. Costs

| Item | Cost |
|---|---|
| `qubell.store`, 3 years | $29.99 + $0.60 ICANN fee (renews at $54.99/year) |
| Mailbox `info@qubell.store`, 4 years | $18.72 (renews at $1.59/month) |
| `qubell-stg.com`, 3 years | The price of a `.com` for 3 years at your chosen registrar |
| Cloudflare, Oracle Always Free, GitHub, R2, UptimeRobot | $0 |
