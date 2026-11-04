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

/** iPhone browsers fall out at pushSupported; those guests keep the in-page sound. */
export async function enablePush({ token, orderId, language, vapidPublicKey }: Target): Promise<PushState> {
  if (!pushSupported(vapidPublicKey)) return "unsupported";
  if ((await Notification.requestPermission()) !== "granted") return "denied";
  await navigator.serviceWorker.register("/sw.js");
  const registration = await navigator.serviceWorker.ready;
  const subscription =
    (await registration.pushManager.getSubscription()) ??
    (await registration.pushManager.subscribe({
      userVisibleOnly: true,
      applicationServerKey: urlBase64ToBytes(vapidPublicKey),
    }));
  // Saved first: a READY right after subscribing must already find its way back to this order.
  await saveOrderLink({ orderId, token, savedAt: Date.now() });
  const keys = subscription.toJSON().keys ?? {};
  const subscriptionId = await savePushSubscription(token, {
    endpoint: subscription.endpoint,
    p256dh: keys.p256dh ?? "",
    auth: keys.auth ?? "",
    language,
  });
  await saveOrderLink({ orderId, token, subscriptionId, savedAt: Date.now() });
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
