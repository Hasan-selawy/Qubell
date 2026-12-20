# Render repair handoff - 2026-11-24

## Objective and authorization
Fix deployment errors and run Qubell on Render. User authorized publication/main merge and Render deployment, and explicitly said to keep going. Preserve unrelated local files. No schema reset or data deletion on Render.

## Current state
- Branch: deploy/render-cutover; HEAD f2084e956536fe3e5ef8849791ec7964c6a69794, pushed.
- PR: https://github.com/Hasan-selawy/Qubell/pull/6. Backend and frontend CI passed on this exact head. Merged into main as aa54ccfe8ab9bc7bee02e2b73956f1472cf1c003 at 2026-11-24 14:01:35 UTC.
- Render service: srv-dbfnaoqjnfac73d0jcsg, https://qubell.onrender.com. Old Pager version still live; all prior Qubell image deploys failed.
- Startup faults fixed: libatomic, public/API port conflict, Next loopback rewrite recursion/TLS error, false health, missing process supervision, disabled workers, destructive reset-on-start.
- Added deploy/render/smoke.mjs. Updated docs/ARCHITECTURE.md, DECISIONS.md and RUNBOOK.md.
- Production image qubell-render:fixed built locally. New valid administrator bootstrap password and Render API key supplied through T3 private secret cards (never copy values into chat/files). Render password policy validated. Admin__Password updated, ENABLE_WORKERS=1, RENDER_RESET_SCHEMA=0, autoDeploy off. Repository access is now confirmed. Render source changed successfully to private Hasan-selawy/Qubell, main, Docker runtime. Deployment dep-dc2pjhrrjlhs73de7hr0 of aa54ccfe8ab9bc7bee02e2b73956f1472cf1c003 started at 14:05:59 UTC and is building. Removed obsolete PG* and RENDER_RESET_SCHEMA env variables.

## Checks completed
- Production Docker build; smoke against actual API/database/frontend: health, landing, demo, queue, lifecycle/undo, stale revisions, CSRF, guest isolation, iframe CSP, revocation.
- Four actual-container Playwright journeys: English/Arabic x light/dark at 390px; phone waiting/ready, no page errors or overflow. Script .tmp/render-browser.cjs with LOCAL_RENDER_CHECK=1 routes browser traffic to local container; unset to test live.
- Runs under 512 MB and 0.5 CPU with both workers (~272 MiB after browser journeys).
- Killing Next stops whole container (exit 1). RENDER_RESET_SCHEMA=1 refuses startup without touching database. bash syntax and git diff --check pass.
- Local demo start budget hit after repeated runs; cleared ONLY demo_budgets in disposable qubell_render_check DB and reran all four journeys successfully. Live limit is 5 starts/IP/hour; plan live smoke plus four browser cases accordingly.

## Prior blocker (resolved at 14:05 UTC)
User said Render app access to Qubell was granted. API still returns 400 "repository URL is invalid or unfetchable" for both canonical URL forms. A follow-up card asks user to confirm linked GitHub provider at https://dashboard.render.com/u/settings#git-providers and selected/saved Qubell app access, or choose private GHCR. No existing Render registry credentials. Repository is private; do NOT publish a public image or use expiring ttl.sh again.
Source PATCH needs serviceDetails.runtime="docker" (not env). Render CLI refuses runtime switching; use API. Correct PATCH also includes repo, branch, autoDeployTrigger off, envSpecificDetails dockerContext '.', dockerfilePath './docker/render.Dockerfile', dockerCommand '', and healthCheckPath '/health'. No successful source update yet.

## Next steps
1. PR #6 is merged and unwatched. Configure Render to build main once the repository connection works. Retried after merge; API still returns 400 repository invalid or unfetchable. User confirmed GitHub connection; source PATCH succeeded. Deploy is now in progress.
2. Complete private Git source configuration (or private GHCR with user-provided credential). Deploy explicitly, inspect build/runtime errors and fix any remaining concrete failures.
3. Run node deploy/render/smoke.mjs live and .tmp/render-browser.cjs without LOCAL_RENDER_CHECK. Check logs/worker health and deployed commit.
4. Remove bootstrap Admin__ settings after successful administrator creation. Remove obsolete PG* reset settings. Do not reset the schema.
5. Account/tenant subdomains need custom DNS/TLS; Render has no configured custom domains. onrender URL only covers public landing/demo. Free tier sleeps and pauses workers; do not claim always-on production push.
6. Update STATE.md/handoff with live result. Stop/remove only qubell-render-check* test containers and qubell-render-check network when done; preserve other running projects.

## Local processes and files
qubell-render-check-final runs on 127.0.0.1:18080, connected to qubell-render-check-db (isolated PostgreSQL 18.6, no published DB port). Earlier qubell-render-check-before/fixed/bind containers are stopped. Network qubell-render-check. Test env .tmp/render-check.env contains certificate data and is ignored; do not print it.
Existing unrelated untracked .tmp-redesign/, docs/QUBELL-REDESIGN-PROMPT.md and web/AGENTS.md preserved. No application/business-code changes in this repair.

Usage allowance unavailable; no percentage or reset time can be reported.


## Resume checkpoint - 2026-11-24 14:20 UTC
- Current branch is fix/render-port-readiness, head 59f93653c7f87756b1d4f7c20ebaa188c2f8d01f; pushed as PR https://github.com/Hasan-selawy/Qubell/pull/7 against main. This supersedes the earlier branch/next-step notes above.
- Caddy now binds PORT before migrations/Next, returns 503 until actual API/database and frontend readiness, and removes the transient readiness marker at start/shutdown. Added deploy/render/check-startup.mjs. Prior-session startup and complete real-container smoke passed at 512 MB/0.1 CPU.
- PR #7 linked to the thread. Backend and Frontend checks are still running on the exact head; no reviews/comments. Do not merge before both succeed. Use the PR watch wake, then inspect readiness and merge under the existing user authorization.
- Fresh Render API verification: private Git repo Hasan-selawy/Qubell, branch main, Docker runtime, /health, auto deploy off. Last deployment dep-dc2pjhrrjlhs73de7hr0 is canceled. No new deployment has started.
- Bootstrap Admin__Email and Admin__Password remain; remove after confirming existing administrator creation. ENABLE_WORKERS present and RENDER_RESET_SCHEMA absent. Existing secret-card file remains available privately; never print it or copy its contents.
- Next: merge verified PR #7, deploy its resulting main commit explicitly, inspect Render startup logs and real health, run live smoke and the four browser variants, remove bootstrap settings, stop/remove only the named qubell-render-check resources, then record the final live result.
- Live start budget is 5/IP/hour. The browser helper reuses a demo session across its four language/theme cases and ends it afterward; use one smoke session plus that browser session.
- Working tree contains unrelated untracked .tmp-redesign/, docs/QUBELL-REDESIGN-PROMPT.md, web/AGENTS.md, and local HANDOFF.md. Preserve these.
- Usage allowance unavailable; user explicitly requested resumption after the prior provider limit failure.


## Release progress - 2026-11-24 14:24 UTC
- Verified PR #7 head 59f93653c7f87756b1d4f7c20ebaa188c2f8d01f has Backend and Frontend SUCCESS, CLEAN merge state and no review objections.
- Merged at 14:21:24 UTC as main d63008ca2d32602a3c502aefa36e080951dbeae8. Remote main verified. PR #7 unwatched after merge.
- Started Render deploy dep-dc2pqv142hec738rge2g at 14:21:48 UTC for that exact main SHA. Build succeeded quickly; update in progress.
- Render logs now detect the intended public port 10000 (previously 3000) and restart the deployment once to apply its network configuration. Admin bootstrap completed, migrations already current, both workers start. Waiting for real API/frontend readiness and traffic cutover before live tests.
- The old Pager instance is still visible in aggregated logs during rollout; distinguish those log entries from the new Qubell instance.
