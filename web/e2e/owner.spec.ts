import {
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

test("watches orders, reports, branding and branches", async ({ page, request, appLocale }) => {
  const t = copy(appLocale);
  const slug = await createTenant(request);
  const { order } = await seedOrder(request, slug, 21);
  await seedOrder(request, slug, 22);
  await transition(request, slug, order.id, "ready");

  await page.goto(tenantUrl(slug, "/owner"));
  await page.waitForURL("**/owner/login");
  await expect(page.getByRole("heading", { name: t.auth.ownerTitle })).toBeVisible();
  await expectAccessible(page);
  await page.getByLabel(t.auth.ownerLogin).fill("owner");
  await page.getByLabel(t.auth.password).fill(PASSWORDS.owner);
  await page.getByRole("button", { name: t.auth.signIn }).click();

  await expect(page.getByTestId("owner-order-21")).toBeVisible();
  await expect(page.getByTestId("owner-order-22")).toBeVisible();
  await expectDocument(page, appLocale);
  await expectAccessible(page);

  await page.getByLabel(t.owner.statusFilter).selectOption("READY");
  await expect(page.getByTestId("owner-order-22")).toHaveCount(0);
  await expect(page.getByTestId("owner-order-21")).toBeVisible();

  const nav = page.getByRole("navigation", { name: t.owner.navigation });
  await nav.getByRole("link", { name: t.owner.tabs.reports }).click();
  await expect(page.getByTestId("report-branch")).toHaveCount(2);
  await expect(page.getByTestId("report-csv")).toHaveAttribute("href", "/api/v1/owner/reports.csv?Period=Today");
  await expectAccessible(page);
  await page.getByLabel(t.owner.period).selectOption("Last30Days");
  await expect(page.getByTestId("report-csv")).toHaveAttribute("href", "/api/v1/owner/reports.csv?Period=Last30Days");
  // Node cannot resolve *.qubell.localhost, and it drops a forged Host header. The signed-in page can fetch the file.
  const csv = await page.evaluate(async () => {
    const response = await fetch("/api/v1/owner/reports.csv?Period=Last30Days");
    return { ok: response.ok, type: response.headers.get("content-type") ?? "", text: await response.text() };
  });
  expect(csv.ok).toBe(true);
  expect(csv.type).toContain("text/csv");
  expect(csv.text).toContain("Abdoun");

  await page.getByLabel(t.owner.trendMetric).selectOption("collected");
  await expect(page.getByRole("group", { name: t.owner.collectedCount }).getByRole("button")).toHaveCount(1);
  const hours = page.getByRole("group", { name: t.owner.created, exact: true }).getByRole("button");
  await hours.first().click();
  await expect(hours.first()).toHaveAttribute("aria-pressed", "true");
  await page.getByLabel(t.owner.period).selectOption("Custom");
  await expect(page.getByTestId("report-csv")).toHaveCount(0);
  await page.getByLabel(t.owner.reportFrom).fill("2026-11-01");
  await page.getByLabel(t.owner.reportTo).fill("2026-11-02");
  await expect(page.getByText(t.owner.noReport)).toBeVisible();
  await expect(page.getByTestId("report-csv")).toHaveAttribute(
    "href",
    "/api/v1/owner/reports.csv?Period=Custom&FromDate=2026-11-01&ToDate=2026-11-02",
  );
  await page.getByLabel(t.owner.reportFrom).fill("2026-11-02");
  await expect(page.getByRole("heading", { name: t.owner.dailyTrend })).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(390);
  await expectAccessible(page);

  await nav.getByRole("link", { name: t.owner.tabs.branding }).click();
  await expect(page.getByLabel(t.owner.primaryColor).nth(1)).toHaveValue("#14bba6");
  await expectAccessible(page);
  await page.getByLabel(t.owner.primaryColor).nth(1).fill("nope");
  await page.getByRole("button", { name: t.common.save }).click();
  await expect(page.getByText(t.validation.color)).toBeVisible();
  await page.getByLabel(t.owner.primaryColor).nth(1).fill("#3053b5");
  await page.getByRole("button", { name: t.common.save }).click();
  await expect(page.getByText(t.owner.brandingSaved)).toBeVisible();
  await page.reload();
  await expect
    .poll(() => page.evaluate(() => getComputedStyle(document.documentElement).getPropertyValue("--accent")))
    .toBe("#3053b5");
  await page.getByTestId("logo-input").setInputFiles({
    name: "logo.png",
    mimeType: "image/png",
    buffer: Buffer.from(
      "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=",
      "base64",
    ),
  });
  await expect(page.getByText(t.owner.logoSaved)).toBeVisible();
  await expect(page.getByRole("img", { name: t.owner.logoPreview })).toBeVisible();

  await nav.getByRole("link", { name: t.owner.tabs.branches }).click();
  const branch = page.getByTestId("owner-branch").first();
  await expect(branch.getByLabel(t.owner.reviewUrl)).toHaveValue("https://g.page/r/layali/review");
  await expectAccessible(page);
  await branch.getByLabel(t.owner.reviewUrl).fill("http://not-secure.example");
  await branch.getByRole("button", { name: t.common.save }).click();
  await expect(branch.getByText(t.validation.reviewUrl)).toBeVisible();
  await branch.getByLabel(t.owner.reviewUrl).fill("https://g.page/r/layali/new");
  await branch.getByLabel(t.owner.socialUrl).fill("https://example.org/layali");
  await branch.getByRole("button", { name: t.common.save }).click();
  await expect(branch.getByText(t.owner.reviewSaved)).toBeVisible();

  await branch.getByRole("button", { name: t.common.resetPassword }).click();
  const dialog = page.getByRole("dialog");
  await dialog.getByRole("button", { name: t.common.generate }).click();
  await expect(dialog.getByLabel(t.common.newPassword)).not.toHaveValue("");
  await dialog.getByRole("button", { name: t.common.save }).click();
  await expect(dialog.getByText(t.common.passwordSaved)).toBeVisible();
  await expectAccessible(page);
  await dialog.getByRole("button", { name: t.common.close }).first().click();

  await page.getByRole("button", { name: t.common.signOut }).click();
  await page.waitForURL("http://qubell.localhost:4300/");
});

test("won't let a counter account into the owner workspace", async ({ page, request, appLocale }) => {
  const t = copy(appLocale);
  const slug = await createTenant(request);
  await page.goto(tenantUrl(slug, "/owner/login"));
  await page.getByLabel(t.auth.ownerLogin).fill("counter");
  await page.getByLabel(t.auth.password).fill(PASSWORDS.counter);
  await page.getByRole("button", { name: t.auth.signIn }).click();
  await page.waitForURL("**/counter");
  await page.goto(tenantUrl(slug, "/owner/login"));
  await page.waitForURL("**/counter");
});
