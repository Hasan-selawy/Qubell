# Goal
Implement Phase 3 Application + API on phase-3-api, without pushing.

# Done
[Codex 2026-11-04] Read plan and pager.Net business rules. Added common results, repository and transaction foundation, scoped HTTP adapters, versioned controllers and health/OpenAPI wiring.

# Next
Accounts, restaurants/branches, orders, guest/push, reports; feature tests and exact CI commands.

# Decisions
Use the existing phase plan in docs/PLAN.md; execute inline as the assigned implementation sub-agent. No .planning scaffold exists. Phase 4 signals remain no-op. Usage allowance is unavailable in this host.

[Codex 2026-11-04] Accounts and auth implemented. Owner login/me/logout integration journey passes against PostgreSQL 18; service authorization and password validator tests added. Admin TOTP enrollment remains an operator setup requirement. Next: restaurant/branch management.

[Codex 2026-11-04] Restaurant/branch management journey passes with PostgreSQL 18, including archive/restore and cross-tenant owner branch access. Next: order lifecycle and concurrency tests.

[Codex 2026-11-04] Order integration tests pass: parallel create/idempotency, manual reservation, lifecycle/revisions, reset, QR and cross-tenant access. Exact undo boundary service tests added. Next: guest/push and reports.

[Codex 2026-11-04] Guest and push integration tests pass: token expiry/revocation, cross-tenant GET/subscribe/unsubscribe, review link after collection, cap/upsert and cleanup. Next: reports and final verification.

[Codex 2026-11-04] Reports implemented and tested for all periods, aggregates, CSV injection and cross-tenant branch filters. Resolved SQL alias casing mismatch with EF snake_case conventions. Current unit suite: 27 passing; current integration suite: 23 passing. Completing OpenAPI contract and exact final gates.

[Codex 2026-11-04] Added generated OpenAPI, Mapperly mappings, complete endpoint cookie-replay access matrix, TOTP success/cookie flags, logo normalization/scoping and session revocation tests. Admin email lookup and password-reset/login serialization fixed. Final gates pending.

[Codex 2026-11-04] Phase 3 complete. Exact CI sequence passes: restore, build -warnaserror, format --verify-no-changes, 26 unit, 25 integration and 3 architecture tests. Fixed standalone Identity Data Protection registration via bootstrap regression. Generated OpenAPI has 42 operations. Implementation commits end at 7b77e3385fc052ffb94c915977454a04376f2d7a; evidence is in docs/PHASE3-SUMMARY.md (summary commit e45b908). Branch phase-3-api; no push or merge. Next: parent review, then Phase 4 only when authorized. Admin TOTP bootstrap and Data Protection certificate setup are documented in RUNBOOK.md. No package-version or schema changes. Usage allowance data remains unavailable.

[Codex 2026-11-05] Implemented ordinary-browser Follow push repair and static branch QR lookup on phase-5-frontend. Invalid local VAPID pair replaced in ignored env; API supplies public key; Follow replaces obsolete subscriptions. Workers use background-only DI and start in Development. Added scoped current-run active-order lookup, fresh hashed bearer, durable attempt throttles, owner branch/admin restaurant/branch print and PNG controls. Existing local HTTPS fixes preserved. Stack restarted; HTTPS health, root SW, lookup, :3443 guest URL and public key verified. Checks: 48 unit, 30 integration, 3 architecture; 6 Vitest; 16 guest/branch Playwright journeys passed, print/download verification follows. No packages/schema, push/merge/main/production changes. Actual permission-granted closed-tab OS delivery needs a physical/browser check. Usage allowance unavailable.

[Codex 2026-11-05] Final verification: 8 branch scan/print/download Playwright cases passed across Arabic/English and light/dark, including print-media visibility. Combined with 12 existing guest cases, 20 unique journeys passed. Production web build, lint and typecheck pass. API/notification/maintenance processes run with no startup errors; HTTPS proxy and Next remain running. Test gateway emitted a response-already-sent teardown error after the 8 passing cases; application journeys passed.

[Codex 2026-11-05] Ported public no-login demo on phase-5-frontend: dedicated demo_sessions/demo_orders/demo_budgets migration, hashed Strict HttpOnly cookie, HMAC guest capabilities, 30-minute expiry, 20-order cap, hourly budgets and full revision/undo lifecycle. Root landing Try it now and Demo links open /demo?start=1. Demo shows real counter cards plus a separate small phone iframe using the actual guest UI, three-second polling, QR dialog, external guest link, selector and End controls; no demo push/SignalR. Arabic uses visitor wording and valid UTF-8. Existing PublicHttpsPort, CSRF, guest push and static branch QR preserved. Verified 52 unit, 32 integration, 3 architecture, 6 scoped Vitest, 52 unique Playwright journeys; web build/lint/typecheck, changed-file format and live HTTPS lifecycle smoke pass. Baseline caveats: default Vitest discovers Playwright specs; repository-wide format finds untouched encoding/line-ending issues. Applied additive migration locally and restarted API/workers; ready at https://qubell.localhost:3443/demo?start=1 with no further restart. Commit locally only; no push/merge/main/production changes. Existing untracked web/AGENTS.md left alone. Usage allowance unavailable.
