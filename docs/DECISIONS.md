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

**Consequence:** Guest experience retains waiting games; implement in a later phase when guest UI is built.

## 2026-11-04 — Order numbering mode

**Decision:** Order numbering is a **per-restaurant setting**. Admin chooses **Auto** or **Manual receipt entry** and can switch with one click.

**Context:** Section 1 recommended dropping automatic order numbering for v1; that recommendation is superseded.

**Consequence:**

- Each restaurant stores a numbering mode (auto vs manual receipt entry).
- Admin UI exposes a one-click switch between modes.
- Counter create-order flow follows the restaurant's current mode.
- Schema and API for this setting land with restaurants/orders work (phases 2–3), not in the skeleton.
