// Review captures of the landing journey: each station at its reading position, the kitchen reel, the points and the close.
// Usage: node scripts/film/stations.mjs <out-dir> <width> <height> <ar|en>
import { chromium } from "@playwright/test";
const [out, w, h, loc] = [process.argv[2], +process.argv[3], +process.argv[4], process.argv[5]];
const b = await chromium.launch();
const c = await b.newContext({ viewport: { width: w, height: h }, ignoreHTTPSErrors: true });
await c.addCookies([{ name: "qubell-locale", value: loc, domain: "qubell.localhost", path: "/" }]);
const p = await c.newPage();
await p.goto("https://qubell.localhost:3443/", { waitUntil: "load" });
await p.waitForTimeout(3200);
await p.screenshot({ path: `${out}/${w > 900 ? "desktop" : "mobile"}-${loc}-loud.png` });
const items = await p.locator(".call-station").all();
for (const [i, li] of items.entries()) {
  await li.evaluate((el) =>
    window.scrollBy(0, el.getBoundingClientRect().top - innerHeight * (innerWidth > 860 ? 0.12 : 0.52)),
  );
  await p.waitForTimeout(1800);
  await p.screenshot({ path: `${out}/station-${w}-${i}.png` });
}
await p.locator("#brand").evaluate((el) => el.scrollIntoView({ block: "start" }));
await p.waitForTimeout(2500);
await p.screenshot({ path: `${out}/brand-${w}.png` });
await p.locator("#counter").evaluate((el) => el.scrollIntoView({ block: "start" }));
await p.waitForTimeout(500);
await p.screenshot({ path: `${out}/points-${w}.png` });
await p.locator("#next-step").evaluate((el) => el.scrollIntoView({ block: "end" }));
await p.waitForTimeout(800);
await p.screenshot({ path: `${out}/close-${w}.png` });
await b.close();
