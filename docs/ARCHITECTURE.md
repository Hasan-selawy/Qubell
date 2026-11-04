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

## Frontend

Next.js in `web/` is UI only. Caddy routes `/api/*` and `/hubs/*` to .NET and everything else to Next. No Route Handlers or Server Actions for data.

## Status

Phase 1 (skeleton): empty solution and repo layout. Business logic and database models arrive in later phases. See `docs/PLAN.md`.
