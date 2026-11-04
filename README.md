# Qubell

Restaurant order pager: counter creates orders and prints QR slips; guests follow status live; owners and admins manage restaurants and reports.

## Stack

- **Backend:** .NET 10, ASP.NET Core Web API, EF Core, PostgreSQL 18
- **Frontend:** Next.js 16, React 19, TypeScript (in `web/`)
- **Real-time:** SignalR; guest alerts via Web Push plus in-page sound
- **Workers:** Notification and maintenance workers using a Postgres outbox

## Repository

| Path | Purpose |
|---|---|
| `src/` | Backend projects (API, Application, Infrastructure, Shared, workers, migrator) |
| `tests/` | Unit, integration, and architecture tests |
| `web/` | Next.js app |
| `docs/` | Architecture, decisions, runbook, and the rebuild plan |
| `deploy/` | Compose, Caddy, Postgres init, deploy scripts |
| `docker/` | Dockerfiles |

## Prerequisites

- .NET SDK `10.0.402` (see `global.json`; `rollForward: latestPatch`)
- Node.js 26.x and pnpm 12.16.1 (frontend, later phases)
- Docker (integration tests and local compose)

## Build

```bash
dotnet build Qubell.slnx
```

## Docs

- [Plan](docs/PLAN.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Decisions](docs/DECISIONS.md)
- [Runbook](docs/RUNBOOK.md)
