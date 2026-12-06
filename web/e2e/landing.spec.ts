import { createTenant, expect, expectAccessible, PORT, ROOT, tenantUrl, test } from "./support/fixtures";
import { copy } from "./support/text";

test("animated order numbers stay clear of the hero copy", async ({ page }) => {
  await page.goto("/");
  await page.evaluate(async () => {
    await document.fonts.ready;
  });

  const field = page.locator(".call-field");
  const heroCopy = page.locator(".call-copy");
  for (const viewport of [
    { width: 320, height: 568 },
    { width: 390, height: 844 },
    { width: 844, height: 390 },
    { width: 861, height: 700 },
    { width: 1440, height: 900 },
  ]) {
    await page.setViewportSize(viewport);
    const numbers = (await field.boundingBox())!;
    const content = (await heroCopy.boundingBox())!;
    expect(numbers.y + numbers.height, `at ${viewport.width}×${viewport.height}`).toBeLessThanOrEqual(content.y);
  }

  await expect(field).toHaveCSS("overflow", "clip");
  await expect(field.locator(".call-shout").first()).toHaveCSS("animation-name", "call-shout");
});

test("the rush goes quiet with one Ready tap", async ({ page, appLocale, theme }) => {
  const t = copy(appLocale).landing;
  await page.goto("/");
  await expect(page.getByRole("heading", { level: 1 })).toHaveText(t.heroTitle);
  await expect(page.locator("html")).toHaveAttribute("lang", appLocale);
  await expect(page.locator("html")).toHaveAttribute("dir", appLocale === "ar" ? "rtl" : "ltr");
  await expect(page.getByRole("link", { name: t.tryNow }).first()).toHaveAttribute("href", "/demo?start=1");

  const hero = page.locator(".call-hero");
  const ready = page.getByRole("button", { name: t.pressReady });
  await expect(hero).toHaveAttribute("data-volume", "loud");
  await expect(hero).toHaveCSS("background-color", "rgb(20, 187, 166)");
  await expect(hero.locator("h1")).toHaveCSS("color", "rgb(11, 18, 32)");
  await expect(ready).toHaveCSS("background-color", "rgb(215, 245, 240)");
  await expect(page.locator(".call-close")).toHaveCSS("background-color", "rgb(20, 187, 166)");
  await expect(page.getByLabel(t.heroVideo)).toBeVisible();
  await expectAccessible(page);

  await ready.click();
  await expect(hero).toHaveAttribute("data-volume", "quiet");
  await expect(hero).toHaveCSS("background-color", theme === "dark" ? "rgb(11, 18, 32)" : "rgb(243, 245, 244)");
  await expect(page.getByRole("status")).toHaveText(t.quietLine);
  await expect(page.getByLabel(t.readyVideo)).toBeVisible();
  await expect(page.getByLabel(t.heroVideo)).toBeHidden();
  await expectAccessible(page);

  await page.getByRole("button", { name: t.again }).click();
  await expect(hero).toHaveAttribute("data-volume", "loud");
  await expect(ready).toBeVisible();

  const branding = page.locator("#how #brand");
  await expect(branding).toHaveText(t.brandPreview);
  await expect(branding.locator("img")).toHaveCount(2);
  await expect(page.locator('video source[src*="/kitchen-"]')).toHaveCount(0);

  // The recordings and branding stills ship with the app.
  const media = await page
    .locator("video source, video[poster], #brand img")
    .evaluateAll((nodes) => nodes.map((node) => node.getAttribute("src") ?? node.getAttribute("poster")!));
  expect(media.length).toBeGreaterThan(10);
  const statuses = await page.evaluate(
    (paths) => Promise.all(paths.map(async (path) => [path, (await fetch(path, { method: "HEAD" })).status])),
    [...new Set(media)],
  );
  for (const [path, status] of statuses) expect(status, String(path)).toBe(200);
});

test("the journey swaps its footage as the reader reaches each station", async ({ page, appLocale }) => {
  const t = copy(appLocale).landing;
  await page.goto("/");
  for (const station of t.stations) {
    // Bring the station to the reading line, a little below the middle of the screen.
    await page
      .getByRole("heading", { name: station.title })
      .evaluate((heading) =>
        window.scrollBy(0, heading.closest("li")!.getBoundingClientRect().top - innerHeight * 0.6),
      );
    await expect(page.getByLabel(station.video)).toBeVisible();
  }
  await expectAccessible(page);

  const faq = page.getByRole("button", { name: t.faqs[1]!.q });
  await faq.scrollIntoViewIfNeeded();
  await faq.click();
  await expect(faq).toHaveAttribute("aria-expanded", "true");
  await expect(page.getByText(t.faqs[1]!.a)).toBeVisible();
  await expect(page.getByText(t.faqs[0]!.a)).toBeHidden();

  await expect(page.locator("#faq button")).toHaveCount(9);
  const moreFeatures = t.faqs[8]!;
  await page.getByRole("button", { name: moreFeatures.q }).click();
  await expect(page.getByText(moreFeatures.a)).toBeVisible();
  await expect(page.getByText(t.faqs[1]!.a)).toBeHidden();
});

test("reduced motion keeps the counter quiet and the footage still", async ({ page, appLocale }) => {
  const t = copy(appLocale).landing;
  await page.emulateMedia({ reducedMotion: "reduce" });
  await page.goto("/");
  await expect(page.getByLabel(t.heroVideo)).toBeVisible();
  const state = await page.evaluate(() => ({
    running: document.getAnimations().filter((animation) => animation.playState === "running").length,
    playing: Array.from(document.querySelectorAll("video")).filter((video) => !video.paused).length,
  }));
  expect(state).toEqual({ running: 0, playing: 0 });
  await page.getByRole("button", { name: t.play }).first().click();
  await expect(page.getByRole("button", { name: t.pause }).first()).toBeVisible();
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
