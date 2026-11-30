import type { Page } from "@playwright/test";
import {
  CONTROL,
  createTenant,
  expect,
  expectAccessible,
  expectDocument,
  PASSWORDS,
  seedOrder,
  tenantUrl,
  test,
  transition,
} from "./support/fixtures";
import { copy } from "./support/text";

async function signIn(page: Page, slug: string, locale: "ar" | "en") {
  const t = copy(locale);
  await page.goto(tenantUrl(slug, "/counter"));
  await page.waitForURL("**/counter/login");
  await page.getByLabel(t.auth.branchLogin).fill("counter");
  await page.getByLabel(t.auth.password).fill(PASSWORDS.counter);
  await page.getByRole("button", { name: t.auth.signIn }).click();
  await expect(page.getByTestId("live-state")).toHaveAttribute("data-state", "live");
}

test("wears the restaurant's logo and colours", async ({ page, request, appLocale }) => {
  const plain = await createTenant(request);
  await signIn(page, plain, appLocale);
  const header = page.getByTestId("app-header");
  await expect(header.getByTestId("header-initials")).toHaveText(/^L/);
  await expect(header).not.toHaveAttribute("data-branded");

  const branded = await createTenant(request, { primaryColor: "#e3263e", secondaryColor: "#f7e21a", logo: true });
  await signIn(page, branded, appLocale);
  await expect(header).toHaveAttribute("data-branded", "two");
  await expect(header).toHaveCSS("border-top-color", "rgb(227, 38, 62)");
  await expect
    .poll(() => header.getByTestId("header-logo").evaluate((image: HTMLImageElement) => image.naturalWidth))
    .toBeGreaterThan(0);
  await expectAccessible(page);
});

test("runs a manual receipt from creation to undo", async ({ page, request, appLocale, theme }) => {
  const t = copy(appLocale);
  const slug = await createTenant(request, { numbering: "MANUAL" });

  await page.goto(tenantUrl(slug, "/counter/login"));
  await expect(page.getByRole("heading", { name: t.auth.counterTitle })).toBeVisible();
  await expectDocument(page, appLocale, theme);
  await expectAccessible(page);

  await page.getByLabel(t.auth.branchLogin).fill("counter");
  await page.getByLabel(t.auth.password).fill("wrong-password");
  await page.getByRole("button", { name: t.auth.signIn }).click();
  await expect(page.getByTestId("notice")).toHaveText(t.errors.auth.invalid_login);

  await signIn(page, slug, appLocale);
  await expectDocument(page, appLocale, theme);
  await expectAccessible(page);

  // Manual numbering: the receipt number is required and validated.
  await page.getByTestId("new-order").click();
  await page.getByRole("button", { name: t.counter.generateQr }).click();
  await expect(page.getByText(t.validation.receipt)).toBeVisible();
  await expectAccessible(page);
  await page.getByLabel(t.counter.receiptNumber).fill("142");
  await page.getByRole("button", { name: t.counter.generateQr }).click();

  const dialog = page.getByRole("dialog");
  await expect(dialog.getByRole("heading", { name: "#142" })).toBeVisible();
  await expect(dialog.getByRole("img")).toBeVisible();
  await expect(dialog.getByRole("link", { name: t.counter.openGuest })).toHaveAttribute("href", /\/o\/[0-9a-f]{64}$/);
  await expectAccessible(page);
  await dialog.getByRole("button", { name: t.common.close }).click();

  const card = page.getByTestId("order-142");
  await expect(card).toHaveAttribute("data-status", "PREPARING");
  await expect(page.getByTestId("count-PREPARING")).toHaveText("1");

  await card.getByRole("button", { name: t.counter.markReady }).click();
  await expect(card).toHaveAttribute("data-status", "READY");
  await card.getByRole("button", { name: t.counter.undoReady }).click();
  await expect(card).toHaveAttribute("data-status", "PREPARING");
  await card.getByRole("button", { name: t.counter.markReady }).click();
  await expect(card).toHaveAttribute("data-status", "READY");
  await expectAccessible(page);

  await card.getByRole("button", { name: t.counter.collected, exact: true }).click();
  await expect(page.getByTestId("order-142")).toHaveCount(0);

  // Collection can be undone from history within the 180-second window.
  await page.getByRole("link", { name: t.counter.history }).click();
  const row = page.getByTestId("history-142");
  await expect(row).toBeVisible();
  await expectAccessible(page);
  await row.getByRole("button").click();
  await expect(row).toHaveCount(0);
  await page.getByRole("link", { name: t.counter.backToBoard }).click();
  await expect(page.getByTestId("order-142")).toHaveAttribute("data-status", "READY");
});

test("rejects a receipt number already in use", async ({ page, request, appLocale }) => {
  const t = copy(appLocale);
  const slug = await createTenant(request, { numbering: "MANUAL" });
  await seedOrder(request, slug, 55);
  await signIn(page, slug, appLocale);

  await page.getByTestId("new-order").click();
  await page.getByLabel(t.counter.receiptNumber).fill("55");
  await page.getByRole("button", { name: t.counter.generateQr }).click();
  await expect(page.getByRole("dialog").getByTestId("notice")).toHaveText(t.errors.order.number_unavailable);
});

test("numbers automatically, cancels, and resets", async ({ page, request, appLocale }) => {
  const t = copy(appLocale);
  const slug = await createTenant(request, { numbering: "AUTO" });
  await signIn(page, slug, appLocale);

  // AUTO creates straight away, with no receipt dialog.
  await page.getByTestId("new-order").click();
  const dialog = page.getByRole("dialog");
  await expect(dialog.getByRole("heading", { name: "#1" })).toBeVisible();
  await dialog.getByRole("button", { name: t.common.close }).click();

  await page.getByRole("button", { name: t.counter.resetNumbering }).isDisabled();
  const card = page.getByTestId("order-1");
  await card.getByRole("button", { name: t.counter.cancelOrder }).click();
  await page.getByRole("dialog").getByRole("button", { name: t.counter.cancelOrder }).click();
  await expect(page.getByTestId("order-1")).toHaveCount(0);

  await page.getByRole("button", { name: t.counter.resetNumbering }).click();
  await page.getByRole("dialog").getByRole("button", { name: t.counter.resetNumbering }).click();
  await expect(page.getByText(t.counter.resetDone)).toBeVisible();
  await page.getByTestId("new-order").click();
  await expect(page.getByRole("dialog").getByRole("heading", { name: "#1" })).toBeVisible();
});

test("matches automatic numbering to the till receipt", async ({ page, request, appLocale, theme }) => {
  const t = copy(appLocale);
  const slug = await createTenant(request, { numbering: "AUTO" });
  await signIn(page, slug, appLocale);
  await expectDocument(page, appLocale, theme);

  const newOrder = page.getByTestId("new-order");
  await expect(newOrder).toHaveText(t.counter.newOrderNumbered.replace("{number}", "1"));
  await page.getByRole("button", { name: t.counter.matchReceipt }).click();
  const dialog = page.getByRole("dialog");
  const input = dialog.getByLabel(t.counter.receiptNumber);
  await expect(input).toHaveValue("1");
  await expectAccessible(page);

  await input.fill("77");
  await dialog.getByRole("button", { name: t.common.save }).click();
  await expect(dialog).toBeHidden();
  await expect(newOrder).toHaveText(t.counter.newOrderNumbered.replace("{number}", "77"));
  await newOrder.click();
  await expect(dialog.getByRole("heading", { name: "#77" })).toBeVisible();
  await dialog.getByRole("button", { name: t.common.close }).click();
  await expect(page.getByTestId("order-77")).toBeVisible();
  await expect(newOrder).toHaveText(t.counter.newOrderNumbered.replace("{number}", "78"));
  await expectAccessible(page);
});

test("follows other tills live and handles a stale revision", async ({ page, request, appLocale }) => {
  const t = copy(appLocale);
  const slug = await createTenant(request, { numbering: "MANUAL" });
  const { order } = await seedOrder(request, slug, 9);
  await signIn(page, slug, appLocale);
  const card = page.getByTestId("order-9");
  await expect(card).toHaveAttribute("data-status", "PREPARING");

  // Changed over the hub refreshes the board well inside the 5-second poll.
  await transition(request, slug, order.id, "ready");
  await expect(card).toHaveAttribute("data-status", "READY", { timeout: 2000 });

  await request.post(`${CONTROL}/tenants/${slug}/orders/${order.id}/bump`);
  await card.getByRole("button", { name: t.counter.undoReady }).click();
  await expect(page.getByTestId("notice")).toHaveText(t.errors.order.stale_revision);
  await expect(card).toHaveAttribute("data-status", "READY");
});

test("retries a lost create with the same idempotency key", async ({ page, request, appLocale }) => {
  const t = copy(appLocale);
  const slug = await createTenant(request, { numbering: "AUTO" });
  await signIn(page, slug, appLocale);

  const keys: string[] = [];
  let dropped = false;
  await page.route("**/api/v1/counter/orders", async (route) => {
    keys.push((await route.request().headerValue("idempotency-key")) ?? "");
    if (dropped) return route.continue();
    dropped = true;
    return route.abort();
  });

  await page.getByTestId("new-order").click();
  await expect(page.getByTestId("notice")).toHaveText(t.errors.network);
  await page.getByTestId("retry-create").click();
  await expect(page.getByRole("dialog").getByRole("heading", { name: "#1" })).toBeVisible();
  expect(keys).toHaveLength(2);
  expect(keys[0]).toBeTruthy();
  expect(keys[1]).toBe(keys[0]);
});
