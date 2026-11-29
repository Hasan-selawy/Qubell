import {
  createTenant,
  expect,
  expectAccessible,
  expectDocument,
  seedOrder,
  tenantUrl,
  test,
  transition,
  PASSWORDS,
} from "./support/fixtures";
import en from "../src/i18n/messages/en.json";
import ar from "../src/i18n/messages/ar.json";

test("branch scan falls back to receipt entry when no fresh order exists", async ({
  page,
  request,
  appLocale,
  theme,
}) => {
  const t = (appLocale === "ar" ? ar : en).branchQr;
  const slug = await createTenant(request);
  const { order } = await seedOrder(request, slug, 42);
  await transition(request, slug, order.id, "ready");
  const noOrder = page.waitForResponse((response) => response.url().endsWith("/latest") && response.status() === 404);
  await page.goto(tenantUrl(slug, `/b/${order.branchId}`));
  await noOrder;
  await expect(page.getByRole("heading", { name: "Abdoun" })).toBeVisible();
  await expectDocument(page, appLocale, theme);
  await expectAccessible(page);
  await page.getByLabel(t.number).fill("42");
  await page.getByRole("button", { name: t.view }).click();
  await expect(page.getByTestId("guest-page")).toHaveAttribute("data-status", "READY");
  await expect(page.getByRole("heading", { level: 1 })).toContainText("42");
});

test("branch scans open different orders and allow a receipt correction", async ({
  page,
  request,
  appLocale,
  theme,
}) => {
  const t = (appLocale === "ar" ? ar : en).branchQr;
  const slug = await createTenant(request);
  const { order } = await seedOrder(request, slug, 42);
  const { guestPath: receiptPath } = await seedOrder(request, slug, 98);
  const branchUrl = tenantUrl(slug, `/b/${order.branchId}`);
  const scans: string[] = [];
  page.on("request", (req) => {
    if (req.method() === "POST" && req.url().endsWith("/latest")) scans.push(req.url());
  });

  await page.goto(branchUrl);
  await expect(page.getByRole("heading", { level: 1 })).toContainText("#98");
  await expect(page.getByTestId("guest-page")).toHaveAttribute("data-status", "PREPARING");
  await expectDocument(page, appLocale, theme);
  await expectAccessible(page);

  await page.goto(branchUrl);
  await expect(page.getByRole("heading", { level: 1 })).toContainText("#42");
  await page.getByRole("link", { name: t.notYourNumber }).click();
  await expect(page).toHaveURL(`${branchUrl}?manual=1`);
  await expect(page.getByLabel(t.number)).toBeVisible();
  await expectAccessible(page);
  await page.getByLabel(t.number).fill("98");
  await page.getByRole("button", { name: t.view }).click();
  await expect(page.getByRole("heading", { level: 1 })).toContainText("#98");
  expect(scans).toHaveLength(2);
  await page.goto(tenantUrl(slug, receiptPath));
  await expect(page.getByRole("heading", { level: 1 })).toContainText("#98");
  await expect(page.getByRole("link", { name: t.notYourNumber })).toHaveCount(0);
});

test("owner prints a branch poster and downloads its PNG", async ({ page, request, appLocale, theme }) => {
  const copy = appLocale === "ar" ? ar : en;
  const t = copy.branchQr;
  const slug = await createTenant(request);
  await page.route("**/api/v1/owner/branches/*/qr", (route) =>
    route.fulfill({
      json: {
        success: true,
        data: {
          guestUrl: tenantUrl(slug, "/b/01234567-1234-1234-1234-0123456789ab"),
          image: "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=",
        },
      },
    }),
  );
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
  await page.evaluate(() => {
    Object.assign(window, {
      print: () => {
        document.body.dataset.printed = "yes";
      },
    });
  });
  await page.getByRole("button", { name: t.print, exact: true }).click();
  await expect(page.locator("body")).toHaveAttribute("data-printed", "yes");
  await page.emulateMedia({ media: "print" });
  await expect(page.getByRole("img", { name: t.alt })).toBeVisible();
  await expect(page.getByRole("button", { name: t.print, exact: true })).toBeHidden();
});
