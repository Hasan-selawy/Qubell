// Playwright stand-in for Caddy plus the .NET API, mirroring deploy/Caddyfile: /api and /hubs are answered
// here and everything else is proxied to Next with its Host intact. Each test provisions its own tenant, so
// journeys run in parallel. Host tenancy, Origin + XSRF, revisions and the SignalR wire protocol are enforced
// the way the API enforces them, so the frontend exercises its real paths. See docs/RUNBOOK.md.
import { randomBytes, randomUUID } from "node:crypto";
import { createServer, request as httpRequest } from "node:http";

const PORT = Number(process.env.GATEWAY_PORT ?? 4300);
const WEB_PORT = Number(process.env.WEB_PORT ?? 3100);
const ROOT = process.env.ROOT_DOMAIN ?? "qubell.localhost";
const portless = (host) => host?.split(":")[0]?.toLowerCase() ?? "";
const UNDO_MS = 30000;
const QR_PNG = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=";

const PASSWORDS = { owner: "Owner-Pass-123!", counter: "Counter-Pass-123!", admin: "Admin-Pass-1234!" };
const ADMIN_LOGIN = "admin@qubell.store";

const tenants = new Map();
const sessions = new Map();
const hubConnections = new Map();

// A 1x1 PNG stands in for an uploaded logo.
const LOGO_PNG = Buffer.from(
  "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==",
  "base64",
);

function provision({
  numbering = "MANUAL",
  primaryColor = null,
  secondaryColor = null,
  defaultLanguage = "Ar",
  logo = false,
  name = "Layali Cafe",
} = {}) {
  const slug = `e2e-${randomBytes(4).toString("hex")}`;
  const id = randomUUID();
  const tenant = {
    restaurant: {
      id,
      name,
      slug,
      timeZone: "Asia/Amman",
      primaryColor,
      secondaryColor,
      defaultLanguage,
      orderNumberingMode: numbering,
      archived: false,
      logoUrl: logo ? `/api/v1/public/logos/${id}/0a1b2c` : null,
    },
    branches: [
      {
        id: randomUUID(),
        restaurantId: id,
        name: "Abdoun",
        reviewUrl: "https://g.page/r/layali/review",
        socialUrl: "https://example.org/layali",
        archived: false,
      },
      { id: randomUUID(), restaurantId: id, name: "Sweifieh", reviewUrl: null, archived: false },
    ],
    orders: [],
    numbering: { run: 1, lastNumber: 0, queueRevision: 0 },
    links: new Map(),
    keys: new Map(),
    push: [],
  };
  tenants.set(slug, tenant);
  return tenant;
}

function createOrder(tenant, number) {
  const counters = tenant.numbering;
  let value = number ?? counters.lastNumber + 1;
  while (
    number == null &&
    tenant.orders.some(
      (order) =>
        order.number === value &&
        (order.run === counters.run || order.status === "PREPARING" || order.status === "READY"),
    )
  ) {
    value++;
  }
  counters.lastNumber = Math.max(counters.lastNumber, value);
  counters.queueRevision += 1;
  const order = {
    id: randomUUID(),
    branchId: tenant.branches[0].id,
    run: counters.run,
    number: value,
    status: "PREPARING",
    revision: 1,
    queueSequence: counters.queueRevision,
    createdAt: new Date().toISOString(),
    readyAt: null,
    collectedAt: null,
    cancelledAt: null,
  };
  tenant.orders.push(order);
  broadcast(tenant, order);
  return order;
}

function runResponse(numbering) {
  return { ...numbering, nextNumber: numbering.lastNumber === 2_147_483_647 ? null : numbering.lastNumber + 1 };
}

function issueLink(tenant, order) {
  const token = randomBytes(32).toString("hex");
  tenant.links.set(token, order.id);
  return `http://${tenant.restaurant.slug}.${ROOT}:${PORT}/o/${token}`;
}

const transitions = {
  ready: (o) => o.status === "PREPARING" && { status: "READY", readyAt: new Date().toISOString() },
  "undo-ready": (o) => o.status === "READY" && { status: "PREPARING", readyAt: null },
  collect: (o) => o.status === "READY" && { status: "COLLECTED", collectedAt: new Date().toISOString() },
  "undo-collect": (o) =>
    o.status === "COLLECTED" &&
    Date.now() - Date.parse(o.collectedAt) < UNDO_MS && { status: "READY", collectedAt: null },
  cancel: (o) =>
    (o.status === "PREPARING" || o.status === "READY") && {
      status: "CANCELLED",
      cancelledAt: new Date().toISOString(),
    },
};

function applyTransition(tenant, order, action) {
  const change = transitions[action](order);
  if (!change) return false;
  Object.assign(order, change, { revision: order.revision + 1 });
  if (change.status === "COLLECTED" || change.status === "CANCELLED") tenant.push = [];
  broadcast(tenant, order);
  return true;
}

function send(connection, message) {
  connection.stream?.write(`data: ${JSON.stringify(message)}\x1e\n\n`);
}

function broadcast(tenant, order) {
  const message = { type: 1, target: "Changed", arguments: [order.id, order.revision] };
  const queueMessage = { type: 1, target: "QueueChanged", arguments: [] };
  for (const connection of hubConnections.values()) {
    if (
      connection.groups.has(`branch:${order.branchId}`) ||
      connection.groups.has(`restaurant:${tenant.restaurant.id}`) ||
      connection.groups.has(`order:${order.id}`)
    ) {
      send(connection, message);
    }
    if (connection.groups.has(`branch-queue:${order.branchId}`)) {
      send(connection, queueMessage);
    }
  }
}

// ---- HTTP helpers ----

const json = (res, status, body, headers = {}) => {
  res.writeHead(status, { "content-type": "application/json", ...headers });
  res.end(JSON.stringify(body));
};
const ok = (res, data, headers) => json(res, 200, { isSuccess: true, data, error: null, traceId: "e2e" }, headers);
const fail = (res, status, code, fields = null) =>
  json(res, status, { isSuccess: false, data: null, error: { code, message: code, fields }, traceId: "e2e" });

const readBody = (req) =>
  new Promise((resolve) => {
    const chunks = [];
    req.on("data", (chunk) => chunks.push(chunk));
    req.on("end", () => resolve(Buffer.concat(chunks).toString("utf8")));
  });

const parseCookies = (req) =>
  Object.fromEntries(
    (req.headers.cookie ?? "")
      .split(";")
      .map((pair) => pair.trim().split("="))
      .filter(([name]) => name),
  );

const xsrfFor = (sid) => `xsrf-${sid ?? "anonymous"}`;

function resolveHost(req) {
  const name = portless(req.headers.host);
  if (name === `admin.${ROOT}`) return { admin: true };
  if (name.endsWith(`.${ROOT}`)) {
    const tenant = tenants.get(name.slice(0, -(ROOT.length + 1)));
    return tenant ? { tenant } : { missing: true };
  }
  return {};
}

// ---- API ----

function login(res, scope, body, sid) {
  const { identifier, password } = body;
  const respond = (account) => {
    sessions.set(sid, { ...account, tenant: scope.tenant, adminWorld: scope.admin ? newAdminWorld() : undefined });
    ok(
      res,
      { requiresTwoFactor: false, account },
      {
        "set-cookie": `qubell-session=${sid}; Path=/; HttpOnly; SameSite=Strict`,
      },
    );
  };
  if (scope.tenant && identifier === "owner" && password === PASSWORDS.owner) {
    return respond({ id: randomUUID(), kind: "Owner", name: "Rana", branchId: null });
  }
  if (scope.tenant && identifier === "counter" && password === PASSWORDS.counter) {
    return respond({ id: randomUUID(), kind: "Branch", name: "Abdoun", branchId: scope.tenant.branches[0].id });
  }
  return fail(res, 400, "auth.invalid_login");
}

function newAdminWorld() {
  const owner = { id: randomUUID(), login: "rana", name: "Rana", disabled: false };
  return { owners: [owner], restaurants: [] };
}

const page = (items, query) => {
  const number = Number(query.get("Page") ?? 1);
  const size = Number(query.get("PageSize") ?? 50);
  return { items: items.slice((number - 1) * size, number * size), page: number, pageSize: size, total: items.length };
};

async function tenantApi(req, res, path, query, tenant, session, body) {
  const { method } = req;
  const isBranch = session?.kind === "Branch";
  const isOwner = session?.kind === "Owner";
  let match;

  if (method === "GET" && (match = path.match(/^\/public\/logos\/([^/]+)\/([^/]+)$/))) {
    if (match[1] !== tenant.restaurant.id || !tenant.restaurant.logoUrl) return fail(res, 404, "logo.not_found");
    res.writeHead(200, { "content-type": "image/png", "cache-control": "public, max-age=31536000, immutable" });
    return res.end(LOGO_PNG);
  }
  if (method === "GET" && (match = path.match(/^\/public\/tenants\/([^/]+)\/branding$/))) {
    return match[1] === tenant.restaurant.slug ? ok(res, tenant.restaurant) : fail(res, 404, "restaurant.not_found");
  }
  if (method === "GET" && (match = path.match(/^\/guest\/branches\/([^/]+)$/))) {
    const branch = tenant.branches.find((entry) => entry.id === match[1] && !entry.archived);
    return branch
      ? ok(res, { restaurantName: tenant.restaurant.name, branchName: branch.name })
      : fail(res, 404, "guest.not_found");
  }
  if (method === "POST" && (match = path.match(/^\/guest\/branches\/([^/]+)\/latest$/))) {
    const branch = tenant.branches.find((entry) => entry.id === match[1] && !entry.archived);
    const cutoff = Date.now() - 180_000;
    const order =
      branch &&
      tenant.orders.findLast(
        (entry) =>
          entry.branchId === branch.id &&
          entry.run === tenant.numbering.run &&
          entry.status === "PREPARING" &&
          !entry.branchClaimedAt &&
          Date.parse(entry.createdAt) >= cutoff,
      );
    if (!order) return fail(res, 404, "guest.not_found");
    order.branchClaimedAt = new Date().toISOString();
    return ok(res, { guestUrl: issueLink(tenant, order) });
  }
  if (method === "POST" && path === "/guest/branches/lookup") {
    const branch = tenant.branches.find((entry) => entry.id === body.branchId && !entry.archived);
    const order =
      branch &&
      tenant.orders.find(
        (entry) =>
          entry.branchId === branch.id &&
          entry.run === tenant.numbering.run &&
          entry.number === Number(body.number) &&
          (entry.status === "PREPARING" || entry.status === "READY"),
      );
    if (!order) return fail(res, 404, "guest.not_found");
    order.branchClaimedAt ??= new Date().toISOString();
    return ok(res, { guestUrl: issueLink(tenant, order) });
  }
  if ((match = path.match(/^\/guest\/orders\/([0-9a-f]{64})$/)) && method === "GET") {
    const order = tenant.orders.find((entry) => entry.id === tenant.links.get(match[1]));
    if (!order || order.status === "CANCELLED") return fail(res, 404, "guest.not_found");
    return ok(res, {
      orderId: order.id,
      number: order.number,
      status: order.status,
      revision: order.revision,
      restaurantName: tenant.restaurant.name,
      ordersAhead:
        order.status === "PREPARING"
          ? tenant.orders.filter(
              (o) => o.branchId === order.branchId && o.status === "PREPARING" && o.queueSequence < order.queueSequence,
            ).length
          : null,
      socialUrl: order.status === "COLLECTED" ? tenant.branches[0].socialUrl : null,
      reviewUrl: order.status === "COLLECTED" ? tenant.branches[0].reviewUrl : null,
    });
  }
  if ((match = path.match(/^\/guest\/orders\/([0-9a-f]{64})\/push-subscriptions(?:\/([^/]+))?$/))) {
    if (!tenant.links.has(match[1])) return fail(res, 404, "guest.not_found");
    if (method === "POST") {
      const subscription = { id: randomUUID(), ...body };
      tenant.push.push(subscription);
      return ok(res, subscription.id);
    }
    if (method === "DELETE") {
      tenant.push = tenant.push.filter((entry) => entry.id !== match[2]);
      return ok(res, true);
    }
  }

  if (path.startsWith("/counter/")) {
    if (!session) return fail(res, 401, "auth.required");
    if (!isBranch) return fail(res, 403, "auth.forbidden");
    const active = tenant.orders.filter((o) => o.status === "PREPARING" || o.status === "READY");
    if (method === "GET" && path === "/counter/orders/active") {
      return ok(res, { orders: page(active, query), numbering: runResponse(tenant.numbering) });
    }
    if (method === "GET" && path === "/counter/orders/history") {
      const done = tenant.orders.filter((o) => o.status === "COLLECTED" || o.status === "CANCELLED").reverse();
      return ok(res, page(done, query));
    }
    if (method === "POST" && path === "/counter/orders") {
      const key = req.headers["idempotency-key"];
      if (!key) return fail(res, 400, "order.idempotency_key");
      if (tenant.keys.has(key)) {
        const order = tenant.keys.get(key);
        return ok(res, { order, guestUrl: issueLink(tenant, order) });
      }
      const automatic = tenant.restaurant.orderNumberingMode === "AUTO";
      if (automatic && body.number != null) return fail(res, 400, "order.automatic_number");
      if (!automatic && body.number == null) return fail(res, 400, "order.number_required");
      if (tenant.orders.some((o) => o.number === body.number && o.run === tenant.numbering.run)) {
        return fail(res, 409, "order.number_unavailable");
      }
      const order = createOrder(tenant, body.number ?? null);
      tenant.keys.set(key, order);
      broadcast(tenant, order);
      return ok(res, { order, guestUrl: issueLink(tenant, order) });
    }
    if ((match = path.match(/^\/counter\/orders\/([^/]+)\/qr$/)) && method === "GET") {
      const order = tenant.orders.find((o) => o.id === match[1]);
      if (!order) return fail(res, 404, "order.not_found");
      return ok(res, { guestUrl: issueLink(tenant, order), image: QR_PNG });
    }
    if ((match = path.match(/^\/counter\/orders\/([^/]+)\/(ready|undo-ready|collect|undo-collect|cancel)$/))) {
      const order = tenant.orders.find((o) => o.id === match[1]);
      if (!order) return fail(res, 404, "order.not_found");
      if (body.expectedRevision !== order.revision) return fail(res, 409, "order.stale_revision");
      if (!applyTransition(tenant, order, match[2])) return fail(res, 400, "order.invalid_transition");
      return ok(res, order);
    }
    if (method === "POST" && path === "/counter/runs/reset") {
      if (active.length > 0) return fail(res, 409, "order.reset_blocked");
      if (body.expectedRun !== tenant.numbering.run) return fail(res, 409, "data.conflict");
      tenant.numbering = { run: tenant.numbering.run + 1, lastNumber: 0, queueRevision: 0 };
      return ok(res, runResponse(tenant.numbering));
    }
    if (method === "POST" && path === "/counter/runs/next-number") {
      if (body.expectedRun !== tenant.numbering.run) return fail(res, 409, "order.stale_run");
      if (tenant.restaurant.orderNumberingMode !== "AUTO") return fail(res, 400, "order.manual_numbering");
      if (!Number.isInteger(body.nextNumber) || body.nextNumber < 1 || body.nextNumber > 999_999_999) {
        return fail(res, 400, "validation.failed");
      }
      tenant.numbering.lastNumber = body.nextNumber - 1;
      tenant.numbering.queueRevision++;
      return ok(res, runResponse(tenant.numbering));
    }
  }

  if (path.startsWith("/owner/")) {
    if (!session) return fail(res, 401, "auth.required");
    if (!isOwner) return fail(res, 403, "auth.forbidden");
    if (method === "GET" && path === "/owner/restaurant") return ok(res, tenant.restaurant);
    if (method === "GET" && path === "/owner/branches") return ok(res, tenant.branches);
    if (method === "GET" && path === "/owner/orders") {
      const branch = query.get("BranchId");
      const status = query.get("Status");
      const items = tenant.orders.filter((o) => (!branch || o.branchId === branch) && (!status || o.status === status));
      return ok(res, page(items, query));
    }
    if (method === "GET" && path === "/owner/reports") {
      const branch = query.get("BranchId");
      const fromDate = query.get("FromDate") ?? "2026-11-04";
      const toDate = query.get("ToDate") ?? "2026-11-04";
      const empty = fromDate === "2026-11-01";
      const metrics = (created) => ({
        created,
        collected: created ? created - 3 : 0,
        cancelled: created ? 1 : 0,
        active: created ? 2 : 0,
        completionRate: created ? (created - 3) / created : null,
        cancellationRate: created ? 1 / created : null,
        prepareMedianSeconds: created ? 420 : null,
        prepareAverageSeconds: created ? 451.5 : null,
        pickupMedianSeconds: created ? 45 : null,
        pickupAverageSeconds: created ? 62 : null,
      });
      const branches = tenant.branches.filter((entry) => !branch || entry.id === branch)
        .map((entry) => ({ branchId: entry.id, branchName: entry.name, ...metrics(empty ? 0 : 12), previous: metrics(0) }));
      const summary = metrics(branches.reduce((total, entry) => total + entry.created, 0));
      return ok(res, {
        restaurantId: tenant.restaurant.id,
        timeZone: tenant.restaurant.timeZone,
        period: query.get("Period"),
        fromDate,
        toDate,
        fromUtc: "2026-11-03T22:00:00Z",
        toUtc: "2026-11-04T22:00:00Z",
        branches,
        summary,
        previous: metrics(0),
        previousFromDate: "2026-11-03",
        previousToDate: "2026-11-03",
        daily: [{ date: fromDate, created: summary.created, collected: summary.collected, cancelled: summary.cancelled }],
        hourly: Array.from({ length: 24 }, (_, hour) => ({ hour, created: hour === 12 ? summary.created : 0 })),
      });
    }
    if (method === "GET" && path === "/owner/reports.csv") {
      res.writeHead(200, { "content-type": "text/csv", "content-disposition": "attachment; filename=report.csv" });
      return res.end("branch,created\nAbdoun,12\n");
    }
    if (method === "PUT" && path === "/owner/branding") {
      Object.assign(tenant.restaurant, body);
      return ok(res, tenant.restaurant);
    }
    if (method === "PUT" && path === "/owner/logo") {
      return ok(res, { content: body.content, contentType: "image/png", hash: "abc123" });
    }
    if ((match = path.match(/^\/owner\/branches\/([^/]+)\/review-url$/)) && method === "PUT") {
      const branch = tenant.branches.find((entry) => entry.id === match[1]);
      if (!branch) return fail(res, 404, "branch.not_found");
      branch.reviewUrl = body.reviewUrl;
      if (body.socialUrl != null) branch.socialUrl = body.socialUrl || null;
      return ok(res, branch);
    }
    if ((match = path.match(/^\/owner\/branches\/([^/]+)\/reset-password$/)) && method === "POST") {
      return ok(res, true);
    }
  }
  return fail(res, 404, "http.error");
}

function adminApi(req, res, path, session, body) {
  const { method } = req;
  if (!session || session.kind !== "Admin")
    return fail(res, session ? 403 : 401, session ? "auth.forbidden" : "auth.required");
  const world = session.adminWorld;
  let match;
  if (path === "/admin/owners" && method === "GET") return ok(res, world.owners);
  if (path === "/admin/owners" && method === "POST") {
    if (world.owners.some((entry) => entry.login === body.login)) return fail(res, 409, "account.login_taken");
    const owner = { id: randomUUID(), login: body.login, name: body.name, disabled: false };
    world.owners.push(owner);
    return ok(res, owner);
  }
  if ((match = path.match(/^\/admin\/owners\/([^/]+)\/disable$/))) {
    world.owners.find((entry) => entry.id === match[1]).disabled = true;
    return ok(res, true);
  }
  if (/^\/admin\/owners\/[^/]+\/reset-password$/.test(path)) return ok(res, true);
  if (path === "/admin/restaurants" && method === "GET") return ok(res, world.restaurants);
  if (path === "/admin/restaurants" && method === "POST") {
    if (world.restaurants.some((entry) => entry.slug === body.slug)) return fail(res, 409, "restaurant.slug_taken");
    const restaurant = {
      id: randomUUID(),
      name: body.name,
      slug: body.slug,
      timeZone: body.timeZone,
      primaryColor: null,
      secondaryColor: null,
      defaultLanguage: "Ar",
      orderNumberingMode: "MANUAL",
      archived: false,
      logoUrl: null,
    };
    world.restaurants.push(restaurant);
    return ok(res, restaurant);
  }
  if ((match = path.match(/^\/admin\/restaurants\/([^/]+)\/(branding|logo)$/)) && method === "PUT") {
    const restaurant = world.restaurants.find((entry) => entry.id === match[1]);
    if (!restaurant) return fail(res, 404, "restaurant.not_found");
    if (match[2] === "logo") {
      restaurant.logoUrl = `data:image/png;base64,${body.content}`;
      return ok(res, { content: body.content, contentType: "image/png", hash: "admin1" });
    }
    if (!/^#[0-9a-f]{6}$/i.test(body.primaryColor ?? "")) return fail(res, 400, "validation.failed");
    Object.assign(restaurant, {
      primaryColor: body.primaryColor.toLowerCase(),
      secondaryColor: body.secondaryColor ? body.secondaryColor.toLowerCase() : null,
      defaultLanguage: body.defaultLanguage ?? restaurant.defaultLanguage,
    });
    return ok(res, restaurant);
  }
  if ((match = path.match(/^\/admin\/restaurants\/([^/]+)(?:\/(archive|restore|numbering-mode))?$/))) {
    const restaurant = world.restaurants.find((entry) => entry.id === match[1]);
    if (!restaurant) return fail(res, 404, "restaurant.not_found");
    if (match[2] === "archive") restaurant.archived = true;
    else if (match[2] === "restore") restaurant.archived = false;
    else if (match[2] === "numbering-mode") restaurant.orderNumberingMode = body.mode;
    else Object.assign(restaurant, { name: body.name, timeZone: body.timeZone });
    return ok(res, restaurant);
  }
  if (path === "/admin/branches" && method === "POST") {
    return ok(res, {
      id: randomUUID(),
      restaurantId: body.restaurantId,
      name: body.name,
      reviewUrl: null,
      archived: false,
    });
  }
  if ((match = path.match(/^\/admin\/branches\/([^/]+)\/([^/]+)\/(archive|restore)$/))) {
    return ok(res, {
      id: match[2],
      restaurantId: match[1],
      name: "Abdoun",
      reviewUrl: null,
      archived: match[3] === "archive",
    });
  }
  if (/^\/admin\/branches\/[^/]+\/[^/]+\/reset-password$/.test(path)) return ok(res, true);
  return fail(res, 404, "http.error");
}

// Isolated demo fixture. Real persistence, budgets and tenant boundaries are tested in DemoApiTests.
const demos = new Map();
async function handleDemo(req, res, url) {
  const jar = Object.fromEntries((req.headers.cookie ?? "").split(";").map((x) => x.trim().split("=")));
  let session = demos.get(jar["qubell-demo"]);
  const path = url.pathname.slice("/api/v1/demo/".length);
  const raw = await readBody(req);
  const body = raw ? JSON.parse(raw) : {};
  if (req.method !== "GET" && !req.headers["x-xsrf-token"]) return fail(res, 403, "auth.csrf");
  if (path === "start") {
    if (!session) {
      const token = randomUUID();
      session = { orders: [], links: new Map() };
      demos.set(token, session);
      res.setHeader("Set-Cookie", `qubell-demo=${token}; Path=/; HttpOnly; SameSite=Strict`);
    }
    return ok(res, true);
  }
  if (path.startsWith("guest/orders/")) {
    const token = path.split("/").at(-1);
    for (const demo of demos.values()) {
      const row = demo.orders.find((r) => demo.links.get(token) === r.order.id);
      if (row)
        return ok(res, {
          orderId: row.order.id,
          number: row.order.number,
          status: row.order.status,
          revision: row.order.revision,
          restaurantName: "Layali Caf\u00e9",
          ordersAhead:
            row.order.status === "PREPARING"
              ? demo.orders.filter(
                  (o) => o.order.status === "PREPARING" && o.order.queueSequence < row.order.queueSequence,
                ).length
              : null,
          reviewUrl: null,
        });
    }
    return fail(res, 404, "guest.invalid");
  }
  if (!session) return fail(res, 401, "demo.ended");
  if (path === "end") {
    demos.delete(jar["qubell-demo"]);
    return ok(res, true);
  }
  if (path === "orders" && req.method === "GET") return ok(res, session.orders);
  if (path === "orders") {
    const token = randomBytes(32).toString("hex");
    const order = {
      id: body.key,
      branchId: randomUUID(),
      run: 1,
      number: body.number,
      status: "PREPARING",
      revision: 1,
      queueSequence: session.orders.length + 1,
      createdAt: new Date().toISOString(),
      readyAt: null,
      collectedAt: null,
      cancelledAt: null,
    };
    const row = { order, guestUrl: `http://${ROOT}:${PORT}/demo/o/${token}` };
    session.orders.push(row);
    session.links.set(token, order.id);
    return ok(res, row);
  }
  const [, id, action] = path.split("/");
  const order = session.orders.find((r) => r.order.id === id)?.order;
  if (!order) return fail(res, 404, "order.not_found");
  if (action === "qr")
    return ok(res, { guestUrl: session.orders.find((r) => r.order.id === id).guestUrl, image: QR_PNG });
  const change = transitions[action]?.(order);
  if (!change) return fail(res, 409, "INVALID_TRANSITION");
  Object.assign(order, change);
  order.revision++;
  return ok(res, order);
}

async function handleApi(req, res, url) {
  const path = url.pathname.slice("/api/v1".length);
  const lowered = path.toLowerCase();
  const scope = resolveHost(req);
  if (scope.missing) return fail(res, 404, "tenant.not_found");

  const cookies = parseCookies(req);
  const sid = cookies["qubell-session"];
  const session = sid ? sessions.get(sid) : undefined;

  const extra = {};
  if (req.method === "GET") {
    extra["set-cookie"] = `XSRF-TOKEN=${xsrfFor(session ? sid : null)}; Path=/; SameSite=Strict`;
    const original = res.writeHead.bind(res);
    res.writeHead = (status, headers) => original(status, { ...extra, ...headers });
  }

  let body = {};
  if (req.method !== "GET" && req.method !== "HEAD") {
    const origin = req.headers.origin;
    const sameOrigin = origin === `http://${req.headers.host}`;
    const validToken = req.headers["x-xsrf-token"] === xsrfFor(session ? sid : null);
    if (!sameOrigin || !validToken) return fail(res, 403, "auth.csrf");
    const raw = await readBody(req);
    body = raw ? JSON.parse(raw) : {};
  }

  if (lowered === "/auth/me" && req.method === "GET") {
    if (!session) return fail(res, 401, "auth.required");
    const { id, kind, name, branchId } = session;
    return ok(res, { id, kind, name, branchId });
  }
  if (lowered === "/auth/login" && req.method === "POST") {
    if (scope.admin) {
      if (body.identifier !== ADMIN_LOGIN || body.password !== PASSWORDS.admin)
        return fail(res, 400, "auth.invalid_login");
      const account = { id: randomUUID(), kind: "Admin", name: "Admin", branchId: null };
      const newSid = randomUUID();
      sessions.set(newSid, { ...account, adminWorld: newAdminWorld() });
      return ok(
        res,
        { requiresTwoFactor: false, account },
        { "set-cookie": `qubell-session=${newSid}; Path=/; HttpOnly; SameSite=Strict` },
      );
    }
    return login(res, scope, body, randomUUID());
  }
  if (lowered === "/auth/logout" && req.method === "POST") {
    sessions.delete(sid);
    return ok(res, true, { "set-cookie": "qubell-session=; Path=/; Max-Age=0" });
  }

  if (path.startsWith("/admin/")) {
    if (!scope.admin) return fail(res, 404, "http.error");
    return adminApi(req, res, path, session, body);
  }
  if (!scope.tenant) return fail(res, 404, "http.error");
  return tenantApi(req, res, path, url.searchParams, scope.tenant, session, body);
}

// ---- SignalR over Server-Sent Events: the JSON hub protocol, record separator included ----

async function handleHub(req, res, url) {
  const scope = resolveHost(req);
  if (url.pathname === "/hubs/orders/negotiate" && req.method === "POST") {
    await readBody(req);
    const connectionToken = randomUUID();
    hubConnections.set(connectionToken, { groups: new Set(), scope, stream: null, cookies: parseCookies(req) });
    return json(res, 200, {
      connectionId: connectionToken,
      connectionToken,
      negotiateVersion: 1,
      availableTransports: [{ transport: "ServerSentEvents", transferFormats: ["Text"] }],
    });
  }
  const token = url.searchParams.get("id");
  const connection = hubConnections.get(token);
  if (!connection) return json(res, 404, {});

  if (req.method === "GET") {
    res.writeHead(200, { "content-type": "text/event-stream", "cache-control": "no-cache", connection: "keep-alive" });
    res.write(":\n\n");
    connection.stream = res;
    req.on("close", () => hubConnections.delete(token));
    return undefined;
  }
  if (req.method === "DELETE") {
    connection.stream?.end();
    hubConnections.delete(token);
    res.writeHead(202);
    return res.end();
  }

  const raw = await readBody(req);
  res.writeHead(200);
  res.end();
  for (const frame of raw.split("\x1e").filter(Boolean)) {
    const message = JSON.parse(frame);
    if (message.protocol) {
      connection.stream?.write(`data: {}\x1e\n\n`);
    } else if (message.type === 1) {
      const result = invokeHub(connection, message);
      send(connection, { type: 3, invocationId: message.invocationId, result });
    }
  }
  return undefined;
}

function invokeHub(connection, { target, arguments: args }) {
  const tenant = connection.scope.tenant;
  if (!tenant) return false;
  if (target === "FollowOrder") {
    const orderId = tenant.links.get(args[0]);
    if (!orderId) return false;
    connection.groups.add(`order:${orderId}`);
    const order = tenant.orders.find((entry) => entry.id === orderId);
    if (order) connection.groups.add(`branch-queue:${order.branchId}`);
    return true;
  }
  if (target === "JoinBranch") {
    const session = sessions.get(connection.cookies["qubell-session"]);
    if (session?.kind !== "Branch") return false;
    connection.groups.add(`branch:${session.branchId}`);
    return true;
  }
  if (target === "JoinRestaurant") {
    const session = sessions.get(connection.cookies["qubell-session"]);
    if (session?.kind !== "Owner") return false;
    connection.groups.add(`restaurant:${tenant.restaurant.id}`);
    return true;
  }
  return false;
}

// ---- Test control surface, used only by Playwright ----

async function handleControl(req, res, url) {
  const raw = await readBody(req);
  const body = raw ? JSON.parse(raw) : {};
  const parts = url.pathname.split("/").filter(Boolean);
  if (req.method === "POST" && url.pathname === "/__test/tenants") {
    return json(res, 200, { slug: provision(body).restaurant.slug });
  }
  const tenant = tenants.get(parts[2]);
  if (!tenant) return json(res, 404, {});
  if (req.method === "POST" && parts[3] === "orders" && parts.length === 4) {
    const order = createOrder(tenant, body.number ?? null);
    const guestUrl = issueLink(tenant, order);
    return json(res, 200, { order, guestPath: new URL(guestUrl).pathname });
  }
  if (req.method === "POST" && parts[3] === "orders" && parts[5] === "transition") {
    const order = tenant.orders.find((entry) => entry.id === parts[4]);
    return json(res, 200, { applied: applyTransition(tenant, order, body.action) });
  }
  if (req.method === "POST" && parts[3] === "orders" && parts[5] === "bump") {
    // Another till moved this order: the revision changes without a broadcast reaching this client first.
    const order = tenant.orders.find((entry) => entry.id === parts[4]);
    order.revision += 1;
    return json(res, 200, { revision: order.revision });
  }
  if (req.method === "GET" && parts[3] === "push") return json(res, 200, tenant.push);
  return json(res, 404, {});
}

// ---- Gateway ----

function proxyToWeb(req, res) {
  const upstream = httpRequest(
    { host: "127.0.0.1", port: WEB_PORT, path: req.url, method: req.method, headers: req.headers },
    (response) => {
      res.writeHead(response.statusCode ?? 502, response.headers);
      response.pipe(res);
    },
  );
  upstream.on("error", () => {
    res.writeHead(502);
    res.end();
  });
  req.pipe(upstream);
}

createServer((req, res) => {
  const url = new URL(req.url, `http://${req.headers.host}`);
  const failed = () => {
    if (!res.headersSent) fail(res, 500, "server.error");
  };
  if (url.pathname.startsWith("/__test/")) return void handleControl(req, res, url).catch(failed);
  if (url.pathname === "/health") return json(res, 200, { status: "Healthy" });
  if (url.pathname.startsWith("/api/v1/demo/")) return void handleDemo(req, res, url).catch(failed);
  if (url.pathname.startsWith("/api/v1")) return void handleApi(req, res, url).catch(failed);
  if (url.pathname.startsWith("/hubs/")) return void handleHub(req, res, url).catch(failed);
  return proxyToWeb(req, res);
}).listen(PORT, "127.0.0.1");
