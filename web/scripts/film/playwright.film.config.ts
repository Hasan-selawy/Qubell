import "../../e2e/support/dns.mjs";
import path from "node:path";
import { defineConfig } from "@playwright/test";
import base from "../../playwright.config";
import type { Options } from "../../e2e/support/fixtures";

/**
 * Records the landing page footage from the real app against the e2e gateway.
 * Run `pnpm build` first, then `pnpm exec playwright test -c scripts/film/playwright.film.config.ts`,
 * then `node scripts/film/encode.mjs`.
 */
export default defineConfig<Options>({
  ...base,
  testDir: ".",
  testMatch: "footage.spec.ts",
  outputDir: "../../test-results/film",
  webServer: (Array.isArray(base.webServer) ? base.webServer : []).map((server) => ({
    ...server,
    cwd: path.resolve(__dirname, "../.."),
  })),
  fullyParallel: false,
  workers: 1,
  timeout: 15 * 60_000,
  projects: [
    { name: "ar", use: { ...base.use, locale: "ar-JO", appLocale: "ar", theme: "light", colorScheme: "light" } },
    { name: "en", use: { ...base.use, locale: "en-US", appLocale: "en", theme: "light", colorScheme: "light" } },
  ],
});
