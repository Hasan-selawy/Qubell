import { mkdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import path from "node:path";
import type { Browser, Locator, Page } from "@playwright/test";
import {
  createTenant,
  expect,
  PASSWORDS,
  ROOT,
  seedOrder,
  tenantUrl,
  test,
  transition,
} from "../../e2e/support/fixtures";
import { copy } from "../../e2e/support/text";

/**
 * Films the real app frame by frame. Page timers run on Playwright's fake clock and every CSS animation
 * is paused and seeked to the same virtual time, so the footage is smooth however slow the screenshots are.
 * Sample restaurants only: every name and colour here is invented and the landing page labels them as samples.
 */
const FPS = 30;
const STEP = 1000 / FPS;
const OUT = path.resolve(__dirname, "../../.film");

const SAMPLES = {
  ar: {
    journey: "شاورما الجبل",
    GRILL: "فحم وملح",
    COFFEE: "بن الصباح",
    BAKERY: "فرن الحارة",
    JUICE: "عصير الوادي",
  },
  en: {
    journey: "Jabal Shawarma",
    GRILL: "Coal & Salt",
    COFFEE: "Sabah Coffee",
    BAKERY: "Hara Oven",
    JUICE: "Wadi Juice",
  },
} as const;
const COLOURS = {
  journey: "#9f2a1f",
  GRILL: "#7c2d12",
  COFFEE: "#2f4b43",
  BAKERY: "#a8485f",
  JUICE: "#c2571a",
} as const;
const SECONDARY_COLOURS = {
  journey: "#efb808",
  GRILL: "#f6bb57",
  COFFEE: "#e7bd85",
  BAKERY: "#f2c360",
  JUICE: "#b4d374",
} as const;

class Reel {
  private frame = 0;
  private time = 0;
  readonly marks: Record<string, number> = {};

  constructor(
    private readonly page: Page,
    private readonly dir: string,
  ) {
    rmSync(dir, { recursive: true, force: true });
    mkdirSync(dir, { recursive: true });
  }

  mark(name: string) {
    this.marks[name] = this.frame;
  }

  /** Advances virtual time and captures one frame per step. */
  async roll(ms: number, capture = true) {
    const frames = Math.round(ms / STEP);
    for (let i = 0; i < frames; i++) {
      await this.page.clock.runFor(STEP);
      this.time += STEP;
      await this.page.evaluate((now) => {
        const w = window as unknown as { __birth?: WeakMap<Animation, number> };
        w.__birth ??= new WeakMap();
        for (const animation of document.getAnimations()) {
          if (!w.__birth.has(animation)) w.__birth.set(animation, now);
          animation.pause();
          animation.currentTime = Math.max(0, now - w.__birth.get(animation)!);
        }
      }, this.time);
      if (!capture) continue;
      this.frame += 1;
      await this.page.screenshot({
        path: path.join(this.dir, `f-${String(this.frame).padStart(5, "0")}.jpg`),
        type: "jpeg",
        quality: 92,
        caret: "hide",
      });
    }
  }

  /** Advances virtual time without filming, for set-up the viewer never sees. */
  async skip(ms: number) {
    await this.roll(ms, false);
  }

  save() {
    writeFileSync(
      path.join(this.dir, "marks.json"),
      JSON.stringify({ fps: FPS, frames: this.frame, marks: this.marks }),
    );
  }
}

/** A soft ring where a finger lands, so a tap reads in silent footage. Then the real click. */
async function tap(page: Page, target: Locator) {
  const box = (await target.boundingBox())!;
  await page.evaluate(
    ({ x, y }) => {
      const ring = document.createElement("div");
      ring.setAttribute("aria-hidden", "true");
      Object.assign(ring.style, {
        position: "fixed",
        left: `${x - 28}px`,
        top: `${y - 28}px`,
        width: "56px",
        height: "56px",
        borderRadius: "50%",
        background: "rgb(17 20 24 / 0.22)",
        border: "2px solid rgb(17 20 24 / 0.5)",
        pointerEvents: "none",
        zIndex: "2147483647",
      });
      document.body.append(ring);
      ring.animate(
        [
          { transform: "scale(0.4)", opacity: 1 },
          { transform: "scale(1.15)", opacity: 0 },
        ],
        { duration: 600, easing: "cubic-bezier(0.16, 1, 0.3, 1)", fill: "forwards" },
      );
    },
    { x: box.x + box.width / 2, y: box.y + box.height / 2 },
  );
  await target.evaluate((element: HTMLElement) => element.click());
}

async function counterPage(browser: Browser, locale: "ar" | "en") {
  const context = await browser.newContext({
    viewport: { width: 1180, height: 820 },
    deviceScaleFactor: 1.5,
    locale: locale === "ar" ? "ar-JO" : "en-US",
  });
  const cookie = { domain: `.${ROOT}`, path: "/", sameSite: "Lax" as const };
  await context.addCookies([
    { name: "qubell-locale", value: locale, ...cookie },
    { name: "qubell-theme", value: "light", ...cookie },
  ]);
  return context.newPage();
}

test("guest journey", async ({ page, request, appLocale }) => {
  const slug = await createTenant(request, {
    name: SAMPLES[appLocale].journey,
    primaryColor: COLOURS.journey,
    secondaryColor: SECONDARY_COLOURS.journey,
    kitchenScene: "GRILL",
    defaultLanguage: appLocale === "ar" ? "Ar" : "En",
  });
  const ahead = [];
  for (const number of [141, 142, 143]) ahead.push(await seedOrder(request, slug, number));
  const mine = await seedOrder(request, slug, 144);

  await page.clock.install();
  await page.goto(tenantUrl(slug, mine.guestPath));
  const reel = new Reel(page, path.join(OUT, appLocale, "journey"));
  reel.mark("scan");
  await reel.roll(3200);
  reel.mark("rail");
  await reel.roll(400);
  for (const order of ahead) {
    await transition(request, slug, order.order.id, "ready");
    await reel.roll(2000);
  }
  await reel.roll(500);
  reel.mark("ready");
  await transition(request, slug, mine.order.id, "ready");
  await reel.roll(3600);
  reel.mark("end");
  await expect(page.getByTestId("ticket-rail")).toHaveAttribute("data-state", "ready");
  reel.save();
});

for (const scene of ["GRILL", "COFFEE", "BAKERY", "JUICE"] as const) {
  test(`kitchen ${scene}`, async ({ page, request, appLocale }) => {
    const slug = await createTenant(request, {
      name: SAMPLES[appLocale][scene],
      primaryColor: COLOURS[scene],
      secondaryColor: SECONDARY_COLOURS[scene],
      kitchenScene: scene,
      defaultLanguage: appLocale === "ar" ? "Ar" : "En",
    });
    for (const number of [27, 28]) await seedOrder(request, slug, number);
    const mine = await seedOrder(request, slug, 29);
    await page.clock.install();
    await page.goto(tenantUrl(slug, mine.guestPath));
    const reel = new Reel(page, path.join(OUT, appLocale, `kitchen-${scene.toLowerCase()}`));
    await reel.skip(3500);
    await expect(page.getByTestId("brand-splash")).toHaveCount(0);
    await reel.roll(4000);
    reel.save();
  });
}

test("counter", async ({ browser, request, appLocale }) => {
  test.setTimeout(5 * 60_000);
  const t = copy(appLocale);
  const slug = await createTenant(request, {
    name: SAMPLES[appLocale].journey,
    primaryColor: COLOURS.journey,
    numbering: "AUTO",
    defaultLanguage: appLocale === "ar" ? "Ar" : "En",
  });
  const earlier = [];
  for (const number of [73, 74, 75, 76]) earlier.push(await seedOrder(request, slug, number));
  await transition(request, slug, earlier[0]!.order.id, "ready");

  const page = await counterPage(browser, appLocale);
  // The e2e gateway answers with a 1px stand-in; show a real, scannable QR (QRCoder, the API's own
  // renderer settings, pointing at https://qubell.store).
  const sampleQr = readFileSync(path.join(__dirname, "sample-qr.png")).toString("base64");
  await page.route("**/api/v1/counter/orders/*/qr", (route) =>
    route.fulfill({ json: { data: { guestUrl: "https://qubell.store", image: sampleQr } } }),
  );
  await page.clock.install();
  await page.goto(tenantUrl(slug, "/counter"));
  await page.waitForURL("**/counter/login");
  await page.getByLabel(t.auth.branchLogin).fill("counter");
  await page.getByLabel(t.auth.password).fill(PASSWORDS.counter);
  await page.getByRole("button", { name: t.auth.signIn }).evaluate((element: HTMLElement) => element.click());
  for (let i = 0; i < 200; i++) {
    await page.clock.runFor(50);
    if (
      (await page
        .getByTestId("live-state")
        .getAttribute("data-state")
        .catch(() => null)) === "live"
    )
      break;
  }
  await expect(page.getByTestId("new-order")).toBeVisible();

  const reel = new Reel(page, path.join(OUT, appLocale, "counter"));
  await reel.roll(1200);
  // Automatic numbering: one tap creates the order and shows its QR.
  await tap(page, page.getByTestId("new-order"));
  await reel.roll(3000);
  await tap(page, page.getByRole("dialog").getByRole("button", { name: t.common.close }));
  await reel.roll(1000);
  await tap(page, page.getByTestId("order-74").getByRole("button", { name: t.counter.markReady }));
  await reel.roll(1400);
  await tap(page, page.getByTestId("order-75").getByRole("button", { name: t.counter.markReady }));
  await reel.roll(1800);
  reel.save();
  await page.context().close();
});
