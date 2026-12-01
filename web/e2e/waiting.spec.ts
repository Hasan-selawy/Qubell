import { createTenant, expect, expectAccessible, seedOrder, tenantUrl, test, transition } from "./support/fixtures";
import { copy } from "./support/text";

test("the ticket rail follows the real queue toward the bell", async ({ page, request, appLocale }) => {
  const t = copy(appLocale);
  const slug = await createTenant(request, { kitchenScene: "GRILL" });
  const earlier = [];
  for (const number of [11, 12, 13, 14, 15, 16]) earlier.push(await seedOrder(request, slug, number));
  const target = await seedOrder(request, slug, 98);
  await page.setViewportSize({ width: 320, height: 844 });
  await page.goto(tenantUrl(slug, target.guestPath));
  await expect(page.getByTestId("brand-splash")).toHaveCount(0);

  const rail = page.getByTestId("ticket-rail");
  await expect(rail).toHaveAttribute("data-ahead", "6");
  await expect(page.getByTestId("ticket-ahead")).toHaveCount(4);
  await expect(page.getByTestId("ticket-more")).toHaveText("+2");
  // The overflow count sits inside the rail, between the visible tickets and the guest's ticket.
  const railBox = (await rail.boundingBox())!;
  const more = (await page.getByTestId("ticket-more").boundingBox())!;
  expect(more.x).toBeGreaterThanOrEqual(railBox.x);
  expect(more.x + more.width).toBeLessThanOrEqual(railBox.x + railBox.width);
  await expect(page.getByTestId("ticket-mine")).toContainText("#98");
  const ticket = (await page.getByTestId("ticket-mine").boundingBox())!;
  expect(ticket.x).toBeGreaterThanOrEqual(railBox.x - 1);
  expect(ticket.x + ticket.width).toBeLessThanOrEqual(railBox.x + railBox.width + 1);
  await expect(page.getByTestId("kitchen-scene")).toHaveAttribute("data-scene", "GRILL");
  await expect(page.getByTestId("kitchen-scene")).toHaveAttribute("data-heat", "1");
  await expectAccessible(page);

  const mineBefore = (await page.getByTestId("ticket-mine").boundingBox())!.x;
  for (const order of earlier.slice(0, 4)) await transition(request, slug, order.order.id, "ready");
  await expect(rail).toHaveAttribute("data-ahead", "2");
  await expect(page.getByTestId("ticket-ahead")).toHaveCount(2);
  await expect(page.getByTestId("ticket-more")).toHaveCount(0);
  await expect(page.getByTestId("kitchen-scene")).toHaveAttribute("data-heat", "2");
  // The guest's ticket has moved toward the bell, whichever side the bell is on.
  await expect
    .poll(async () => Math.abs((await page.getByTestId("ticket-mine").boundingBox())!.x - mineBefore))
    .toBeGreaterThan(40);

  for (const order of earlier.slice(4)) await transition(request, slug, order.order.id, "ready");
  await expect(page.getByTestId("orders-ahead")).toHaveText(t.guest.next);
  await expect(page.getByTestId("ticket-ahead")).toHaveCount(0);
  await expect(page.getByTestId("kitchen-scene")).toHaveAttribute("data-heat", "4");
});

test("the bell sits at the end of the reading direction", async ({ page, request, appLocale }) => {
  const slug = await createTenant(request);
  await seedOrder(request, slug, 1);
  const target = await seedOrder(request, slug, 2);
  await page.goto(tenantUrl(slug, target.guestPath));
  await expect(page.getByTestId("brand-splash")).toHaveCount(0);
  const bell = (await page.locator(".tr-bell").boundingBox())!;
  const mine = (await page.getByTestId("ticket-mine").boundingBox())!;
  if (appLocale === "ar") expect(bell.x).toBeLessThan(mine.x);
  else expect(bell.x).toBeGreaterThan(mine.x);
});

for (const palette of [
  { primary: "#b62927", secondary: "#f8c437", primaryRgb: "rgb(182, 41, 39)", secondaryRgb: "rgb(248, 196, 55)" },
  { primary: "#f5efda", secondary: "#30374b", primaryRgb: "rgb(245, 239, 218)", secondaryRgb: "rgb(48, 55, 75)" },
]) {
  test(`guest order details stay on the theme surface with brand ${palette.primary}`, async ({
    page,
    request,
    appLocale,
    theme,
  }) => {
    const t = copy(appLocale);
    const surface = theme === "light" ? "rgb(255, 255, 255)" : "rgb(20, 29, 47)";
    const slug = await createTenant(request, {
      primaryColor: palette.primary,
      secondaryColor: palette.secondary,
      kitchenScene: "COFFEE",
    });
    const { order, guestPath } = await seedOrder(request, slug, 31);
    await page.goto(tenantUrl(slug, guestPath));
    const top = page.locator(".customer-top");
    const slot = page.locator(".customer-slot");
    const paper = page.locator(".customer-receipt");
    const kitchen = page.getByTestId("kitchen-scene");
    await expect(kitchen).toHaveAttribute("data-scene", "COFFEE");
    await expect(top).toHaveCSS("background-color", palette.primaryRgb);
    await expect(paper).toHaveCSS("background-color", surface);
    await expect(slot).toHaveCSS("background-color", palette.secondaryRgb);
    await expect(page.getByRole("button", { name: t.guest.gamesLabel })).toHaveCSS(
      "background-color",
      palette.secondaryRgb,
    );
    await expect(page.getByTestId("follow-order")).toHaveCSS("background-color", palette.primaryRgb);
    await expectAccessible(page);

    await transition(request, slug, order.id, "ready");
    await expect(page.getByRole("heading", { level: 2, name: t.guest.ready, exact: true })).toBeVisible();
    await expect(top).toHaveCSS("background-color", palette.primaryRgb);
    await expect(paper).toHaveCSS("background-color", surface);
    await expect(slot).toHaveCSS("background-color", palette.secondaryRgb);
    await expect(page.getByTestId("ticket-rail")).toHaveAttribute("data-state", "ready");
    await expect(kitchen).toHaveAttribute("data-heat", "5");
    await expect(page.getByTestId("brand-splash")).toHaveCount(0);
    await expectAccessible(page);
  });
}

for (const scene of ["BAKERY", "JUICE"] as const) {
  test(`renders the ${scene.toLowerCase()} kitchen`, async ({ page, request }) => {
    const slug = await createTenant(request, { kitchenScene: scene });
    const { guestPath } = await seedOrder(request, slug, 5);
    await page.goto(tenantUrl(slug, guestPath));
    await expect(page.getByTestId("kitchen-scene")).toHaveAttribute("data-scene", scene);
    await expect(page.locator(scene === "BAKERY" ? ".ks-oven" : ".ks-jar")).toBeVisible();
  });
}

test("opens with the restaurant's logo once per order", async ({ page, request }) => {
  const slug = await createTenant(request, { logo: true, primaryColor: "#17664e" });
  const { guestPath } = await seedOrder(request, slug, 8);
  await page.goto(tenantUrl(slug, guestPath));
  const splash = page.getByTestId("brand-splash");
  await expect(splash).toBeVisible();
  await expect(splash).toHaveCSS("background-color", "rgb(23, 102, 78)");
  await expect
    .poll(() => splash.locator("img").evaluate((image: HTMLImageElement) => image.naturalWidth))
    .toBeGreaterThan(0);
  await expectAccessible(page);
  await expect(splash).toHaveCount(0, { timeout: 5_000 });
  await expect(page.locator(".customer-logo")).toBeVisible();

  // A reload in the same tab goes straight to the order.
  await page.reload();
  await expect(splash).toHaveCount(0, { timeout: 1_000 });
});

test("reduced motion keeps the page still", async ({ page, request }) => {
  await page.emulateMedia({ reducedMotion: "reduce" });
  const slug = await createTenant(request, { kitchenScene: "JUICE" });
  await seedOrder(request, slug, 1);
  const target = await seedOrder(request, slug, 2);
  await page.goto(tenantUrl(slug, target.guestPath));
  await expect(page.getByTestId("brand-splash")).toHaveCount(0, { timeout: 5_000 });
  await expect(page.getByTestId("ticket-rail")).toBeVisible();
  const running = await page.evaluate(
    () => document.getAnimations().filter((animation) => animation.playState === "running").length,
  );
  expect(running).toBe(0);
});
