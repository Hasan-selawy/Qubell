// Start a fresh container, then run with BASE_URL pointing at its published PORT.
// The public listener must exist before Next, but must not claim readiness early.
import assert from "node:assert/strict";
import { setTimeout } from "node:timers/promises";

const base = process.env.BASE_URL ?? "http://127.0.0.1:18083";
let sawStarting = false;
const deadline = Date.now() + 240000;
while (Date.now() < deadline) {
  let response;
  try {
    response = await fetch(`${base}/health`, { signal: AbortSignal.timeout(5000) });
  } catch {
    await setTimeout(500);
    continue;
  }
  if (response.status === 503) {
    sawStarting = true;
    await setTimeout(500);
    continue;
  }
  assert.equal(response.status, 200, "public port must expose Caddy health, not Next's 404");
  assert.ok(sawStarting, "public port must return 503 during startup");
  assert.equal((await response.json()).data?.status, "Healthy");
  console.log("PASS: public port bound during startup (503), then real Qubell health (200).");
  process.exit(0);
}
throw new Error("Qubell did not become ready within four minutes");
