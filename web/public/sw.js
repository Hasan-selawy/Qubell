// Qubell service worker: shows READY notifications and opens the matching order page.
// No fetch handler and no caching. Handles only push and notificationclick, and shows only validated fields.
// The IndexedDB layout matches src/features/guest/lib/orderStore.ts: database "qubell", store "orders"
// keyed by orderId, entries { orderId, token, subscriptionId?, savedAt }. Push payloads never carry the guest URL.
"use strict";

const DB = "qubell";
const STORE = "orders";
const ORDER_ID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/;
const TOKEN = /^[0-9a-f]{64}$/;
const TAG = /^[0-9a-f]{32}$/;
const MAX_TEXT = 200;

const text = (value) => typeof value === "string" && value.length > 0 && value.length <= MAX_TEXT;

function httpsUrl(value) {
  try {
    const url = new URL(value);
    return url.protocol === "https:" ? url.href : undefined;
  } catch {
    return undefined;
  }
}

function notificationFor(data) {
  const valid =
    data !== null &&
    typeof data === "object" &&
    data.v === 1 &&
    data.kind === "ORDER_READY" &&
    typeof data.orderId === "string" &&
    ORDER_ID.test(data.orderId) &&
    Number.isSafeInteger(data.orderNumber) &&
    data.orderNumber > 0 &&
    text(data.title) &&
    text(data.body) &&
    typeof data.tag === "string" &&
    TAG.test(data.tag);
  if (!valid) {
    return { title: "Qubell", options: { body: "Open Qubell to check your order.", tag: "qubell-update" } };
  }
  return {
    title: data.title,
    options: {
      body: data.body,
      tag: data.tag,
      lang: data.locale === "ar" ? "ar" : "en",
      dir: data.locale === "ar" ? "rtl" : "ltr",
      icon: httpsUrl(data.icon),
      badge: httpsUrl(data.badge),
      renotify: true,
      requireInteraction: true,
      vibrate: [250, 120, 250, 120, 400],
      data: { orderId: data.orderId },
    },
  };
}

self.addEventListener("push", (event) => {
  let data = null;
  try {
    data = event.data?.json() ?? null;
  } catch {
    data = null;
  }
  const { title, options } = notificationFor(data);
  event.waitUntil(self.registration.showNotification(title, options));
});

function pathFor(orderId) {
  return new Promise((resolve) => {
    const request = indexedDB.open(DB, 1);
    request.onupgradeneeded = () => request.result.createObjectStore(STORE, { keyPath: "orderId" });
    request.onerror = () => resolve(null);
    request.onsuccess = () => {
      const db = request.result;
      const read = db.transaction(STORE, "readonly").objectStore(STORE).get(orderId);
      read.onsuccess = () => {
        db.close();
        const { token, scope } = read.result ?? {};
        const prefix = typeof scope === "string" && /^\/r\/[a-z0-9][a-z0-9-]{1,38}[a-z0-9]$/.test(scope) ? scope : "";
        resolve(typeof token === "string" && TOKEN.test(token) ? `${prefix}/o/${token}` : null);
      };
      read.onerror = () => {
        db.close();
        resolve(null);
      };
    };
  });
}

async function openOrder(orderId) {
  const path = typeof orderId === "string" && ORDER_ID.test(orderId) ? await pathFor(orderId) : null;
  const url = new URL(path ?? "/", self.location.origin).href;
  const windows = await self.clients.matchAll({ type: "window", includeUncontrolled: true });
  const open = windows.find((client) => client.url === url);
  if (open) return open.focus();
  return self.clients.openWindow(url);
}

self.addEventListener("notificationclick", (event) => {
  event.notification.close();
  event.waitUntil(openOrder(event.notification.data?.orderId));
});
