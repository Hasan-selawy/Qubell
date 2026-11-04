# Agent rules

Follow `docs/PLAN.md`. Structure, stack, and setup come from the plan; business rules come from the current pager.Net code.

## Rules

- Follow this plan's structure exactly: one class per file, and interfaces in `Abstractions/` folders.
- Use pager.Net only as the source of business rules. Don't copy its structure, Razor Pages, email, pairing codes, or reminders.
- Controllers contain no logic. Services hold all rules. Repositories only access data, always scoped to a restaurant or branch.
- Every new endpoint comes with a validator, service tests, an integration test, and a cross-tenant test.
- No new packages without approval. Exact versions only, in `Directory.Packages.props` or `package.json`.
- Async with `CancellationToken`, `TimeProvider` for time, UTC only, and never `DateTime.Now`.
- Never log secrets, tokens, guest links, or push endpoints.
- Migrations must be named, reviewed, and backward compatible.
- Update `ARCHITECTURE.md`, `DECISIONS.md`, and `RUNBOOK.md` with every change.

## Phases

Work only the current phase from section 16 of the plan. Do not jump ahead.

| Phase | Done when |
|---|---|
| 1. Skeleton | The empty solution builds and CI is green |
| 2. Database | The migration applies to Postgres 18 and constraint tests pass |
| 3. Application + API | All endpoint tests pass, including cross-tenant tests |
| 4. Real-time + workers | READY → push works end to end in tests |
| 5. Frontend | Playwright journeys pass in Arabic and English, light and dark, at phone width |
| 6. Setup | Staging works on a real Android phone (push) and a real iPhone (sound) |
| 7. Go live | Restaurants are live |
