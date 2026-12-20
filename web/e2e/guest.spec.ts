import type { Page } from "@playwright/test";
import {
  CONTROL,
  createTenant,
  expect,
  expectAccessible,
  expectDocument,
  seedOrder,
  tenantUrl,
  test,
  transition,
} from "./support/fixtures";
import { copy } from "./support/text";

/** Stubs what a headless browser can't do, and counts chime playback. Permission and subscribe stay real calls. */
interface AudioLog {
  plays: { src: string; loop: boolean }[];
}
const audioPlays = (page: Page) =>
  page.evaluate(() => (window as unknown as { __audio: AudioLog }).__audio.plays.map((play) => ({ ...play })));

const pushAndAudioStubs = () => {
  // Only audible plays count: a muted "unlock" would not let an iPhone ring later.
  const log: AudioLog = { plays: [] };
  Object.assign(window, { __audio: log });
  HTMLMediaElement.prototype.play = function play() {
    if (!this.muted) log.plays.push({ src: this.src, loop: this.loop });
    return Promise.resolve();
  };
  Object.defineProperty(Notification, "requestPermission", { value: async () => "granted" });
  const subscription = {
    endpoint: "https://fcm.googleapis.com/fcm/send/e2e",
    toJSON: () => ({ keys: { p256dh: "p256dh-key", auth: "auth-key" } }),
  };
  PushManager.prototype.subscribe = async () => subscription as unknown as PushSubscription;
  PushManager.prototype.getSubscription = async () => null;
};

test("follows an order from preparing to review", async ({ page, request, appLocale }) => {
  const t = copy(appLocale);
  const slug = await createTenant(request, { primaryColor: "#a63d27", secondaryColor: "#17664e" });
  const { order, guestPath } = await seedOrder(request, slug, 42);
  await page.addInitScript(pushAndAudioStubs);

  await page.goto(tenantUrl(slug, guestPath));
  await expect(page.getByRole("heading", { level: 2, name: t.guest.preparing })).toBeVisible();
  await expect(page.getByRole("heading", { level: 1 })).toContainText("#42");
  await expectDocument(page, appLocale);
  await expectAccessible(page);

  // One gesture: sound, permission, service worker, subscription.
  await page.getByTestId("follow-order").click();
  await expect(page.getByTestId("push-state")).toHaveText(t.guest.push.on);
  // The tap starts the audible keep-awake loop, then buzzes once, out loud: the unlock phones accept and the
  // guest's proof that sound works.
  expect(await audioPlays(page)).toEqual([
    { src: expect.stringContaining("/sounds/keep-awake.wav"), loop: true },
    { src: expect.stringContaining("/sounds/ready-buzzer.wav"), loop: false },
  ]);
  await expect(page.getByTestId("follow-order")).toHaveText(t.guest.alertsArmed);
  await expect(page.getByTestId("follow-order")).toHaveAccessibleName(new RegExp(t.guest.stopSound));
  const subscriptions = (await (await request.get(`${CONTROL}/tenants/${slug}/push`)).json()) as { language: string }[];
  expect(subscriptions).toHaveLength(1);
  expect(subscriptions[0]?.language).toBe(appLocale === "ar" ? "Ar" : "En");

  // Push payloads carry no guest URL, so the service worker needs this mapping for notificationclick.
  const token = guestPath.split("/").at(-1)!;
  const link = await page.evaluate(
    (orderId) =>
      new Promise<{ token: string } | undefined>((resolve) => {
        const open = indexedDB.open("qubell", 1);
        open.onsuccess = () => {
          const read = open.result.transaction("orders").objectStore("orders").get(orderId);
          read.onsuccess = () => resolve(read.result as { token: string } | undefined);
        };
      }),
    order.id,
  );
  expect(link?.token).toBe(token);
  await expect
    .poll(() => page.evaluate(() => navigator.serviceWorker.getRegistration().then((r) => Boolean(r?.active))))
    .toBe(true);

  // Memory Match while preparing.
  await page.getByRole("button", { name: new RegExp(t.guest.gamesLabel) }).click();
  await page.getByRole("button", { name: new RegExp(t.games.memory) }).click();
  const cards = page.getByTestId("memory-card");
  await expect(cards).toHaveCount(12);
  await cards.nth(0).click();
  await expect(cards.nth(0)).toHaveAttribute("data-state", "revealed");
  await cards.nth(1).click();
  await expect(page.getByTestId("memory-moves")).toHaveText("1");
  await expectAccessible(page);

  // Catch It! while preparing.
  await page.getByRole("button", { name: new RegExp(t.games.catch) }).click();
  const target = page.getByTestId("catch-target").first();
  await expect(target).toBeVisible();
  await target.evaluate((node) => (node as HTMLElement).click());
  await expect(page.getByTestId("catch-score")).toHaveText("1");

  // READY arrives over the hub: bell, focus, chime, and the games close.
  await transition(request, slug, order.id, "ready");
  const readyTitle = page.getByRole("heading", { level: 2, name: t.guest.ready, exact: true });
  await expect(readyTitle).toBeVisible();
  await expect(readyTitle).toBeFocused();
  await expect(page.getByTestId("guest-page")).toHaveAttribute("data-status", "READY");
  await expect(page.getByTestId("memory-card")).toHaveCount(0);
  await expect(page).toHaveTitle(`${t.guest.readyTab} #42 | Qubell`);
  // READY loops the same unlocked buzzer until the guest says they are on their way.
  await expect.poll(async () => (await audioPlays(page)).length).toBe(3);
  expect((await audioPlays(page))[2]).toEqual({ src: expect.stringContaining("/sounds/ready-buzzer.wav"), loop: true });
  await expectAccessible(page);

  await page.getByRole("button", { name: t.guest.onMyWay }).click();
  await expect(page.getByTestId("follow-order")).toHaveText(t.guest.followOrder);

  await expect(page.getByRole("link", { name: t.guest.follow })).toHaveCount(0);
  // Only the counter can collect; the guest then sees the branch review link.
  await transition(request, slug, order.id, "collect");
  await expect(page.getByRole("heading", { level: 2, name: t.guest.collected })).toBeVisible();
  await expect(page.getByRole("link", { name: t.guest.follow })).toHaveAttribute("href", "https://example.org/layali");
  const review = page.getByRole("link", { name: t.guest.review });
  await expect(review).toHaveAttribute("href", "https://g.page/r/layali/review");
  await expect(page.getByTestId("follow-order")).toHaveCount(0);
  await expectAccessible(page);
});

test("explains a link that no longer works", async ({ page, request, appLocale }) => {
  const t = copy(appLocale);
  const slug = await createTenant(request);
  await page.goto(tenantUrl(slug, `/o/${"0".repeat(64)}`));
  await expect(page.getByRole("heading", { level: 1, name: t.guest.unavailable })).toBeVisible();
  await expectDocument(page, appLocale);
  await expectAccessible(page);
});

test("keeps the last status on screen when the connection drops", async ({ page, request, appLocale }) => {
  const t = copy(appLocale);
  const slug = await createTenant(request);
  const { guestPath } = await seedOrder(request, slug, 7);
  await page.goto(tenantUrl(slug, guestPath));
  await expect(page.getByRole("heading", { level: 2, name: t.guest.preparing })).toBeVisible();

  await page.context().setOffline(true);
  await expect(page.getByText(t.guest.offline)).toBeVisible();
  await expect(page.getByText(t.guest.stale)).toBeVisible();
  await expect(page.getByRole("heading", { level: 1 })).toContainText("#7");
  await page.context().setOffline(false);
  await expect(page.getByText(t.guest.offline)).toHaveCount(0);
});

test("queue position updates when earlier orders change without revising the guest order", async ({
  page,
  request,
  appLocale,
}) => {
  const t = copy(appLocale);
  const slug = await createTenant(request);
  const earlier = await seedOrder(request, slug, 90);
  const target = await seedOrder(request, slug, 2);
  await page.goto(tenantUrl(slug, target.guestPath));
  await expect(page.getByTestId("orders-ahead")).toContainText(
    appLocale === "ar" ? "قبلك طلب واحد" : "1 order before you",
  );
  await transition(request, slug, earlier.order.id, "ready");
  await expect(page.getByTestId("orders-ahead")).toHaveText(t.guest.next);
  await transition(request, slug, target.order.id, "ready");
  await expect(page.getByTestId("orders-ahead")).toHaveCount(0);
});
