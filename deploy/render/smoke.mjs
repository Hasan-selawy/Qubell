// Run against the deployed container, not the frontend's mock API gateway.
// BASE_URL may be local HTTP; PUBLIC_ORIGIN is the externally advertised HTTPS origin.
import assert from "node:assert/strict";
import http from "node:http";
import https from "node:https";
import { randomUUID } from "node:crypto";

const base = new URL(process.env.BASE_URL ?? "https://qubell.onrender.com");
const origin = new URL(process.env.PUBLIC_ORIGIN ?? base.origin);
const cookies = new Map();

async function call(path, body, anonymous = false) {
  return new Promise((resolve, reject) => {
    const url = new URL(path, base);
    const request = (url.protocol === "https:" ? https : http).request(url, {
      method: body === undefined ? "GET" : "POST",
      headers: {
        Host: origin.host,
        Origin: origin.origin,
        "Content-Type": "application/json",
        Cookie: anonymous ? "" : [...cookies].map(([k, v]) => `${k}=${v}`).join("; "),
        "X-XSRF-TOKEN": anonymous ? "" : decodeURIComponent(cookies.get("XSRF-TOKEN") ?? ""),
      },
      timeout: 20000,
    }, (response) => {
      if (!anonymous) {
        for (const value of response.headers["set-cookie"] ?? []) {
          const pair = value.split(";")[0];
          const equals = pair.indexOf("=");
          cookies.set(pair.slice(0, equals), pair.slice(equals + 1));
        }
      }
      let raw = "";
      response.on("data", (chunk) => { raw += chunk; });
      response.on("end", () => {
        let json;
        try { json = JSON.parse(raw); } catch { /* HTML and static assets. */ }
        resolve({ status: response.statusCode, headers: response.headers, raw, data: json?.data, error: json?.error });
      });
    });
    request.on("timeout", () => request.destroy(new Error("Request timed out")));
    request.on("error", reject);
    request.end(body === undefined ? undefined : JSON.stringify(body));
  });
}

assert.equal((await call("/health")).data?.status, "Healthy", "Qubell API health");
const landing = await call("/");
assert.equal(landing.status, 200, "landing status");
assert.ok(landing.raw.includes("/_next/"), "new Next.js application, not the old Pager site");
assert.ok(landing.raw.includes("/demo?start=1"), "landing demo link");
assert.equal(cookies.has("__Host-qubell-demo"), false, "landing does not create a demo");
const missingTenant = `render-check-${randomUUID().slice(0, 8)}`;
for (const path of ["/api/v1/auth/me", "/hubs/orders/negotiate"]) {
  const scoped = await call(`/r/${missingTenant}${path}`);
  assert.equal(scoped.status, 404, `missing restaurant ${path}`);
  assert.equal(scoped.error?.code, "tenant.not_found", `restaurant ${path} reaches the API`);
}
assert.equal((await call("/demo?start=1")).status, 200, "demo page");
await call("/api/v1/auth/me");
assert.equal((await call("/api/v1/demo/start", {})).status, 200, "anonymous demo start with CSRF");
try {
  const first = await call("/api/v1/demo/orders", { number: 141, key: randomUUID() });
  const second = await call("/api/v1/demo/orders", { number: 142, key: randomUUID() });
  assert.equal(first.status, 200, "first order");
  assert.equal(second.status, 200, "second order");
  const { order, guestUrl } = second.data;
  assert.equal(new URL(guestUrl).origin, origin.origin, "guest public origin");
  const guestPath = `/api/v1/demo/guest/orders/${guestUrl.split("/").at(-1)}`;
  assert.equal((await call(guestPath, undefined, true)).data?.ordersAhead, 1, "queue position");
  assert.equal((await call(`/api/v1/demo/orders/${first.data.order.id}/ready`, { expectedRevision: 1 })).status, 200);
  assert.equal((await call(guestPath, undefined, true)).data?.ordersAhead, 0, "queue updates without own revision change");
  assert.equal((await call(`/api/v1/demo/orders/${order.id}/ready`, { expectedRevision: 1 }, true)).status, 403, "guest cannot mutate");
  assert.equal((await call(`/api/v1/demo/orders/${order.id}/ready`, { expectedRevision: 1 })).status, 200);
  assert.equal((await call(guestPath, undefined, true)).data?.status, "READY", "guest ready");
  assert.equal((await call(`/api/v1/demo/orders/${order.id}/collect`, { expectedRevision: 1 })).status, 409, "stale revision");
  for (const [action, revision, status] of [["collect", 2, "COLLECTED"], ["undo-collect", 3, "READY"], ["cancel", 4, "CANCELLED"]]) {
    assert.equal((await call(`/api/v1/demo/orders/${order.id}/${action}`, { expectedRevision: revision })).status, 200, action);
    assert.equal((await call(guestPath, undefined, true)).data?.status, status, "guest lifecycle");
  }
  const guestPage = await call(new URL(guestUrl).pathname);
  assert.equal(guestPage.status, 200, "phone guest page");
  assert.ok(guestPage.headers["content-security-policy"].includes("frame-ancestors 'self'"), "phone iframe policy");
  assert.equal((await call("/api/v1/demo/end", {})).status, 200, "end demo");
  assert.equal((await call(guestPath, undefined, true)).status, 404, "guest revoked");
  console.log("PASS: Qubell health, scoped routing, landing, demo, queue, lifecycle, CSRF, guest isolation, iframe and revocation.");
} finally {
  await call("/api/v1/demo/end", {});
}
