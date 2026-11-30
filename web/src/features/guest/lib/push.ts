import { workspacePrefix } from "../../../shared/lib/hosts";
import { forgetOrderLink, readOrderLink, saveOrderLink } from "./orderStore";
import { deletePushSubscription, savePushSubscription } from "../api/guestApi";

export type PushState = "off" | "working" | "on" | "unsupported" | "denied" | "failed";

interface Target {
  token: string;
  orderId: string;
  language: "Ar" | "En";
  vapidPublicKey: string;
}

function urlBase64ToBytes(value: string): Uint8Array<ArrayBuffer> {
  const base64 = (value + "=".repeat((4 - (value.length % 4)) % 4)).replaceAll("-", "+").replaceAll("_", "/");
  return Uint8Array.from(atob(base64), (character) => character.charCodeAt(0));
}

export const pushSupported = (vapidPublicKey: string): boolean =>
  Boolean(vapidPublicKey) && "serviceWorker" in navigator && "PushManager" in window && "Notification" in window;

/** Permission is requested in the Follow tap before any asynchronous work. */
export async function enablePush({ token, orderId, language, vapidPublicKey }: Target): Promise<PushState> {
  if (!pushSupported(vapidPublicKey)) return "unsupported";
  const permission = new Promise<NotificationPermission>((resolve, reject) => {
    const result = Notification.requestPermission(resolve);
    result?.then(resolve, reject);
  });
  if ((await permission) !== "granted") return "denied";
  await navigator.serviceWorker.register("/sw.js", { scope: "/", updateViaCache: "none" });
  const registration = await navigator.serviceWorker.ready;
  const key = urlBase64ToBytes(vapidPublicKey);
  let subscription = await registration.pushManager.getSubscription();
  const currentKey = subscription?.options.applicationServerKey;
  if (
    subscription &&
    (!currentKey ||
      new Uint8Array(currentKey).length !== key.length ||
      !new Uint8Array(currentKey).every((value, index) => value === key[index]))
  ) {
    await subscription.unsubscribe();
    subscription = null;
  }
  subscription ??= await registration.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: key });
  // Saved first: a READY right after subscribing must already find its way back to this order.
  const scope = workspacePrefix(window.location.pathname);
  await saveOrderLink({ orderId, token, scope, savedAt: Date.now() });
  const keys = subscription.toJSON().keys ?? {};
  const subscriptionId = await savePushSubscription(token, {
    endpoint: subscription.endpoint,
    p256dh: keys.p256dh ?? "",
    auth: keys.auth ?? "",
    language,
  });
  await saveOrderLink({ orderId, token, scope, subscriptionId, savedAt: Date.now() });
  return "on";
}

export async function disablePush(token: string, orderId: string): Promise<void> {
  const link = await readOrderLink(orderId);
  if (link?.subscriptionId) await deletePushSubscription(token, link.subscriptionId);
  await forgetOrderLink(orderId);
}

/** Closes only this order's notification; other orders on the device stay untouched. */
export async function closeOrderNotification(orderId: string): Promise<void> {
  const registration = await navigator.serviceWorker?.getRegistration();
  const notifications = await registration?.getNotifications({ tag: orderId.replaceAll("-", "") });
  notifications?.forEach((notification) => notification.close());
}
