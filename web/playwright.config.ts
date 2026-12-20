import "./e2e/support/dns.mjs";
import { defineConfig } from "@playwright/test";
import type { Options } from "./e2e/support/fixtures";

const ROOT_DOMAIN = "qubell.localhost";
const GATEWAY_PORT = 4300;
const WEB_PORT = Number(process.env.QUBELL_E2E_WEB_PORT ?? 3100);

const matrix = [
  { name: "ar-light", locale: "ar" },
  { name: "en-light", locale: "en" },
] as const;

export default defineConfig<Options>({
  testDir: "./e2e",
  outputDir: "test-results",
  fullyParallel: true,
  forbidOnly: Boolean(process.env.CI),
  retries: 0,
  workers: process.env.CI ? 2 : 4,
  timeout: 60_000,
  expect: { timeout: 10_000 },
  reporter: process.env.CI ? [["list"], ["html", { open: "never" }]] : [["list"]],
  use: {
    baseURL: `http://${ROOT_DOMAIN}:${GATEWAY_PORT}`,
    browserName: "chromium",
    viewport: { width: 390, height: 844 },
    isMobile: true,
    hasTouch: true,
    deviceScaleFactor: 2,
    trace: "retain-on-failure",
    launchOptions: {
      // Chromium already special-cases *.localhost; keep an explicit map for older engines/CI images.
      args: [`--host-resolver-rules=MAP *.${ROOT_DOMAIN} 127.0.0.1, MAP ${ROOT_DOMAIN} 127.0.0.1`],
    },
  },
  projects: matrix.map(({ name, locale }) => ({
    name,
    use: { locale: locale === "ar" ? "ar-JO" : "en-US", appLocale: locale, colorScheme: "light" },
  })),
  webServer: [
    {
      command: "node e2e/support/gateway.mjs",
      url: `http://127.0.0.1:${GATEWAY_PORT}/health`,
      reuseExistingServer: false,
      env: { GATEWAY_PORT: String(GATEWAY_PORT), WEB_PORT: String(WEB_PORT), ROOT_DOMAIN },
    },
    {
      command: "node e2e/support/start-web.mjs",
      port: WEB_PORT,
      reuseExistingServer: false,
      env: {
        WEB_PORT: String(WEB_PORT),
        ROOT_DOMAIN,
        API_INTERNAL_URL: `http://127.0.0.1:${GATEWAY_PORT}`,
        WebPush__PublicKey: "BEl62iUYgUivxIkv69yViEuiBIa-Ib9-SkvMeAtA3LFgDzkrxZJjSgSnfckjBJuBkr3qBUYIHBQFLXYp5Nksh8U",
      },
    },
  ],
});
