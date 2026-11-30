// @vitest-environment jsdom
import { beforeEach, expect, it, vi } from "vitest";
import { enablePush } from "./push";
import { savePushSubscription } from "../api/guestApi";
import { saveOrderLink } from "./orderStore";

vi.mock("../api/guestApi", () => ({
  savePushSubscription: vi.fn().mockResolvedValue("subscription-id"),
  deletePushSubscription: vi.fn(),
}));
vi.mock("./orderStore", () => ({ saveOrderLink: vi.fn(), readOrderLink: vi.fn(), forgetOrderLink: vi.fn() }));
const key = new Uint8Array([4, 1, 2]);
const target = {
  token: "token",
  orderId: "order",
  language: "En" as const,
  vapidPublicKey: btoa(String.fromCharCode(...key)),
};
let requestPermission: ReturnType<typeof vi.fn>;
let subscribe: ReturnType<typeof vi.fn>;
let getSubscription: ReturnType<typeof vi.fn>;
let register: ReturnType<typeof vi.fn>;
beforeEach(() => {
  vi.clearAllMocks();
  window.history.replaceState(null, "", "/");
  requestPermission = vi.fn().mockResolvedValue("granted");
  Object.defineProperty(window, "Notification", { configurable: true, value: { requestPermission } });
  Object.defineProperty(window, "PushManager", { configurable: true, value: class {} });
  subscribe = vi.fn().mockResolvedValue({
    endpoint: "https://push.example/device",
    toJSON: () => ({ keys: { p256dh: "key", auth: "auth" } }),
  });
  getSubscription = vi.fn().mockResolvedValue(null);
  const registration = { pushManager: { subscribe, getSubscription } };
  register = vi.fn().mockResolvedValue(registration);
  Object.defineProperty(navigator, "serviceWorker", {
    configurable: true,
    value: { register, ready: Promise.resolve(registration) },
  });
});
it("asks synchronously from Follow and persists before reporting on", async () => {
  window.history.replaceState(null, "", "/r/crispy-chicken/o/example");
  const result = enablePush(target);
  expect(requestPermission).toHaveBeenCalledOnce();
  expect(register).not.toHaveBeenCalled();
  await expect(result).resolves.toBe("on");
  expect(register).toHaveBeenCalledWith("/sw.js", { scope: "/", updateViaCache: "none" });
  expect(subscribe).toHaveBeenCalledWith({ userVisibleOnly: true, applicationServerKey: key });
  expect(savePushSubscription).toHaveBeenCalledWith("token", {
    endpoint: "https://push.example/device",
    p256dh: "key",
    auth: "auth",
    language: "En",
  });
  expect(saveOrderLink).toHaveBeenLastCalledWith(
    expect.objectContaining({ scope: "/r/crispy-chicken", subscriptionId: "subscription-id" }),
  );
});
it("replaces a subscription made with a different VAPID key", async () => {
  const unsubscribe = vi.fn().mockResolvedValue(true);
  getSubscription.mockResolvedValue({
    options: { applicationServerKey: new Uint8Array([4, 9, 9]).buffer },
    unsubscribe,
  });
  await expect(enablePush(target)).resolves.toBe("on");
  expect(unsubscribe).toHaveBeenCalledOnce();
  expect(subscribe).toHaveBeenCalledOnce();
});
it("reuses a matching subscription and confirms it with the API", async () => {
  const unsubscribe = vi.fn();
  getSubscription.mockResolvedValue({
    options: { applicationServerKey: key.buffer },
    unsubscribe,
    endpoint: "https://push.example/device",
    toJSON: () => ({ keys: { p256dh: "key", auth: "auth" } }),
  });
  await expect(enablePush(target)).resolves.toBe("on");
  expect(unsubscribe).not.toHaveBeenCalled();
  expect(subscribe).not.toHaveBeenCalled();
  expect(savePushSubscription).toHaveBeenCalledOnce();
});
it("surfaces persistence failures and never reports on", async () => {
  vi.mocked(savePushSubscription).mockRejectedValueOnce(new Error("network"));
  await expect(enablePush(target)).rejects.toThrow("network");
});
it("keeps denied permission out of subscribe", async () => {
  requestPermission.mockResolvedValue("denied");
  await expect(enablePush(target)).resolves.toBe("denied");
  expect(subscribe).not.toHaveBeenCalled();
});
