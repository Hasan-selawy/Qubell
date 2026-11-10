import { createTenant, expect, expectAccessible, expectDocument, seedOrder, tenantUrl, test, PASSWORDS } from "./support/fixtures";
import en from "../src/i18n/messages/en.json";
import ar from "../src/i18n/messages/ar.json";

test("branch scan goes straight to receipt entry and then the order", async ({ page, request, appLocale, theme }) => {
  const t = (appLocale === "ar" ? ar : en).branchQr;
  const slug = await createTenant(request);
  const branchId = "01234567-1234-1234-1234-0123456789ab";
  const { guestPath } = await seedOrder(request, slug, 42);
  await page.route("**/api/v1/guest/branches/**", async (route) => {
    if (route.request().method() === "POST") {
      expect(route.request().postDataJSON()).toEqual({ branchId, number: "42" });
      return route.fulfill({ json: { success: true, data: { guestUrl: tenantUrl(slug, guestPath) } } });
    }
    return route.fulfill({ json: { success: true, data: { restaurantName: "Restaurant", branchName: "Branch A" } } });
  });
  await page.goto(tenantUrl(slug, `/b/${branchId}`));
  await expect(page.getByRole("heading", { name: "Branch A" })).toBeVisible();
  await expectDocument(page, appLocale, theme);
  await expectAccessible(page);
  await page.getByLabel(t.number).fill("42");
  await page.getByRole("button", { name: t.view }).click();
  await expect(page).toHaveURL(tenantUrl(slug, guestPath));
  await expect(page.getByRole("heading", { level: 1 })).toContainText("42");
});

test("owner prints a branch poster and downloads its PNG", async ({ page, request, appLocale, theme }) => {
  const copy = appLocale === "ar" ? ar : en;
  const t = copy.branchQr;
  const slug = await createTenant(request);
  await page.route("**/api/v1/owner/branches/*/qr", (route) => route.fulfill({ json: { success: true, data: {
    guestUrl: tenantUrl(slug, "/b/01234567-1234-1234-1234-0123456789ab"),
    image: "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=",
  } } }));
  await page.goto(tenantUrl(slug, "/owner/login"));
  await page.getByLabel(copy.auth.ownerLogin).fill("owner");
  await page.getByLabel(copy.auth.password).fill(PASSWORDS.owner);
  await page.getByRole("button", { name: copy.auth.signIn }).click();
  await page.waitForURL("**/owner");
  await page.goto(tenantUrl(slug, "/owner/branches"));
  await page.getByRole("button", { name: t.title }).first().click();
  await expect(page.getByRole("img", { name: t.alt })).toBeVisible();
  await expectDocument(page, appLocale, theme);
  await expectAccessible(page);
  const download = page.waitForEvent("download");
  await page.getByRole("link", { name: t.download }).click();
  expect((await download).suggestedFilename()).toMatch(/^branch-.*\.png$/);
  await page.evaluate(() => { Object.assign(window, { print: () => { document.body.dataset.printed = "yes"; } }); });
  await page.getByRole("button", { name: t.print, exact: true }).click();
  await expect(page.locator("body")).toHaveAttribute("data-printed", "yes");
  await page.emulateMedia({ media: "print" });
  await expect(page.getByRole("img", { name: t.alt })).toBeVisible();
  await expect(page.getByRole("button", { name: t.print, exact: true })).toBeHidden();
});
