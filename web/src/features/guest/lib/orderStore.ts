/**
 * Maps orderId to guest token on this device. Push payloads never carry the guest URL, so the
 * service worker reads this same store on notificationclick. Keep the layout in step with public/sw.js.
 */
const DB = "qubell";
const STORE = "orders";
const MAX_AGE_MS = 24 * 60 * 60 * 1000;

export interface OrderLink {
  orderId: string;
  token: string;
  scope?: string;
  subscriptionId?: string;
  savedAt: number;
}

function open(): Promise<IDBDatabase> {
  return new Promise((resolve, reject) => {
    const request = indexedDB.open(DB, 1);
    request.onupgradeneeded = () => request.result.createObjectStore(STORE, { keyPath: "orderId" });
    request.onerror = () => reject(request.error);
    request.onsuccess = () => resolve(request.result);
  });
}

async function run<T>(mode: IDBTransactionMode, work: (store: IDBObjectStore) => IDBRequest<T>): Promise<T> {
  const db = await open();
  try {
    return await new Promise<T>((resolve, reject) => {
      const request = work(db.transaction(STORE, mode).objectStore(STORE));
      request.onsuccess = () => resolve(request.result);
      request.onerror = () => reject(request.error);
    });
  } finally {
    db.close();
  }
}

export const readOrderLink = (orderId: string) => run<OrderLink | undefined>("readonly", (store) => store.get(orderId));

export const forgetOrderLink = (orderId: string) => run("readwrite", (store) => store.delete(orderId));

export async function saveOrderLink(link: OrderLink): Promise<void> {
  await run("readwrite", (store) => store.put(link));
  const all = await run<OrderLink[]>("readonly", (store) => store.getAll());
  await Promise.all(
    all.filter((entry) => link.savedAt - entry.savedAt > MAX_AGE_MS).map((entry) => forgetOrderLink(entry.orderId)),
  );
}
