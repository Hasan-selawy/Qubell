import { test, expect, expectDocument, expectAccessible } from "./support/fixtures";
import { copy } from "./support/text";
test("landing opens anonymous cashier and live guest phone", async ({ page, appLocale, theme }) => {
  const t = copy(appLocale);
  await page.goto("/");
  await page
    .getByRole("link", { name: appLocale === "ar" ? "جرّب الآن" : "Try it now", exact: true })
    .first()
    .click();
  await expect(page.getByTestId("demo-cashier")).toBeVisible();
  await expectDocument(page, appLocale, theme);
  await page.getByTestId("new-order").click();
  await page.getByLabel(t.counter.receiptNumber).fill("142");
  await page.getByRole("button", { name: t.counter.generateQr }).click();
  const phone = page.frameLocator("[data-testid=demo-phone] iframe");
  await expect(phone.getByTestId("guest-page")).toHaveAttribute("data-status", "PREPARING");
  await page.getByTestId("order-142").getByRole("button", { name: t.counter.markReady }).click();
  await expect(phone.getByTestId("guest-page")).toHaveAttribute("data-status", "READY");
  await expect(phone.getByText("#142", { exact: true })).toBeVisible();
  await page.getByTestId("order-142").getByRole("button", { name: t.counter.undoReady }).click();
  await page.getByTestId("order-142").getByRole("button", { name: t.counter.showQr }).click();
  await expect(page.getByRole("dialog").getByRole("img")).toBeVisible();
  await page.getByRole("dialog").getByRole("button", { name: t.common.close }).click();
  await expectAccessible(page);
  await expectDocument(page, appLocale, theme);
  const guestLink = page.getByRole("link", {
    name: appLocale === "ar" ? "ليس لديك هاتف آخر؟ افتح صفحة الزائر" : "No second phone? Open the guest page",
  });
  await expect(guestLink).toHaveAttribute("href", /\/demo\/o\/[a-f0-9]{64}$/);
  for (const width of [320, 360, 390, 430]) {
    await page.setViewportSize({ width, height: 844 });
    const layout = await page.evaluate(() => ({ width: innerWidth, scroll: document.documentElement.scrollWidth }));
    expect(layout.width).toBe(width);
    expect(layout.scroll).toBeLessThanOrEqual(width);
  }
});
