import { createTenant, expect, expectAccessible, PORT, ROOT, tenantUrl, test } from "./support/fixtures";
import { copy } from "./support/text";

test("presents the product and its questions", async ({ page, appLocale }) => {
  const t = copy(appLocale).landing;
  await page.goto("/");
  await expect(page.getByRole("heading", { level: 1 })).toContainText(t.heroLine1);
  await expect(page.locator("html")).toHaveAttribute("lang", appLocale);
  await expect(page.locator("html")).toHaveAttribute("dir", appLocale === "ar" ? "rtl" : "ltr");
  await expect(page.getByRole("link", { name: t.tryNow }).first()).toHaveAttribute("href", "/demo?start=1");
  await expect(page.locator(".qb-rail").first()).toBeVisible();
  await expectAccessible(page);

  const faq = page.getByRole("button", { name: t.faqs[1]!.q });
  await faq.scrollIntoViewIfNeeded();
  await faq.click();
  await expect(faq).toHaveAttribute("aria-expanded", "true");
  await expect(page.getByText(t.faqs[1]!.a)).toBeVisible();
  await expect(page.getByText(t.faqs[0]!.a)).toBeHidden();

  const studio = page.getByLabel(t.restaurantName);
  await studio.fill("Beit Salma");
  await expect(page.getByRole("img", { name: t.brandPreview })).toContainText("Beit Salma");

  // Click the visible swatch label; force-clicking the clipped radio is flaky on Linux Chromium.
  await page.locator("#brand .brand-swatch").nth(2).click();
  await expect(page.getByRole("radio", { name: t.palettes[2]! })).toBeChecked();
  await expect(page.getByTestId("brand-palette-hex")).toHaveText("#3053B5");
});

test("starts in light mode even when the device prefers dark", async ({ page, context }) => {
  await context.clearCookies({ name: "qubell-theme" });
  await page.emulateMedia({ colorScheme: "dark" });
  await page.goto("/");
  await expect(page.locator("html")).toHaveAttribute("data-theme", "light");
});

test("switches language through the URL-free cookie", async ({ page, appLocale }) => {
  const other = appLocale === "ar" ? "en" : "ar";
  await page.goto(`/?lang=${other}`);
  await expect(page).toHaveURL(`http://${ROOT}:${PORT}/`);
  await expect(page.locator("html")).toHaveAttribute("lang", other);
});

test("hosts keep their surfaces and the internal paths stay hidden", async ({ page, request }) => {
  const slug = await createTenant(request);

  const apex = await page.goto("/");
  expect(apex?.headers()["content-security-policy"]).toMatch(/script-src 'self' 'nonce-[^']+'/);
  expect(apex?.headers()["x-content-type-options"]).toBe("nosniff");
  expect(apex?.headers()["referrer-policy"]).toBe("no-referrer");

  expect((await page.goto(tenantUrl(slug, `/t/${slug}/counter`)))?.status()).toBe(404);
  expect((await page.goto(`/t/${slug}/counter`))?.status()).toBe(404);
  expect((await page.goto("/admin"))?.status()).toBe(404);
  expect((await page.goto(tenantUrl("no-such-place", "/")))?.status()).toBe(404);

  await page.goto(tenantUrl(slug, "/"));
  await page.waitForURL(tenantUrl(slug, "/counter/login"));
});

test("points sign-in to the restaurant's own address", async ({ page, request, appLocale }) => {
  const t = copy(appLocale);
  const slug = await createTenant(request);
  await page.goto("/login?role=counter");
  await expectAccessible(page);
  await page.getByLabel(t.finder.slug).fill("admin");
  await page.getByRole("button", { name: t.finder.continue }).click();
  await expect(page.getByText(t.validation.slug)).toBeVisible();
  await page.getByLabel(t.finder.slug).fill(slug);
  await page.getByRole("button", { name: t.finder.continue }).click();
  await page.waitForURL(tenantUrl(slug, "/counter/login"));
});
