// Usage: node scripts/film/review.mjs <out-dir> [base-url]
// Review captures of the landing page (desktop + mobile, both languages, light + dark, loud + quiet).
import { chromium } from "@playwright/test";
const out = process.argv[2];
const base = process.argv[3] ?? "https://qubell.localhost:3443";
const shots = [
  ["desktop", 1440, 900, "ar", "light"],
  ["desktop-en", 1440, 900, "en", "light"],
  ["mobile", 390, 844, "ar", "light"],
  ["mobile-en-dark", 390, 844, "en", "dark"],
];
const browser = await chromium.launch();
for (const [name, width, height, locale, theme] of shots) {
  const context = await browser.newContext({
    viewport: { width, height },
    ignoreHTTPSErrors: true,
    deviceScaleFactor: 1,
    reducedMotion: "reduce",
  });
  const host = new URL(base).hostname;
  await context.addCookies(
    ["qubell-locale", "qubell-theme"].map((n, i) => ({ name: n, value: i ? theme : locale, domain: host, path: "/" })),
  );
  const page = await context.newPage();
  await page.goto(base + "/", { waitUntil: "load" });
  await page.waitForTimeout(2500);
  await page.screenshot({ path: `${out}/${name}-fold.png` });
  await page.getByRole("button", { name: locale === "ar" ? "اضغط «جاهز»" : "Tap Ready" }).click();
  await page.waitForTimeout(1200);
  await page.screenshot({ path: `${out}/${name}-quiet.png` });
  // Walk the page so in-view footage and the journey stage settle, then capture it whole.
  const total = await page.evaluate(() => document.documentElement.scrollHeight);
  for (let y = 0; y < total; y += height / 2) {
    await page.evaluate((v) => window.scrollTo(0, v), y);
    await page.waitForTimeout(120);
  }
  await page.evaluate(() => window.scrollTo(0, 0));
  await page.waitForTimeout(400);
  await page.screenshot({ path: `${out}/${name}.png`, fullPage: true });
  await context.close();
}
await browser.close();
