import "./dns.mjs";
import AxeBuilder from "@axe-core/playwright";
import { expect, test as base, type APIRequestContext, type Page } from "@playwright/test";

export interface Options {
  appLocale: "ar" | "en";
  theme: "light" | "dark";
}

interface TenantSeed {
  numbering?: "AUTO" | "MANUAL";
  primaryColor?: string;
  secondaryColor?: string;
  defaultLanguage?: "Ar" | "En";
  kitchenScene?: "GRILL" | "COFFEE" | "BAKERY" | "JUICE";
  logo?: boolean;
  name?: string;
}

export interface SeededOrder {
  order: { id: string; number: number; branchId: string };
  guestPath: string;
}

export const ROOT = "qubell.localhost";
export const PORT = 4300;
export const CONTROL = `http://127.0.0.1:${PORT}/__test`;
export const tenantUrl = (slug: string, path = "/") => `http://${slug}.${ROOT}:${PORT}${path}`;
export const adminUrl = (path = "/") => `http://admin.${ROOT}:${PORT}${path}`;

export const PASSWORDS = { owner: "Owner-Pass-123!", counter: "Counter-Pass-123!", admin: "Admin-Pass-1234!" };

export async function createTenant(request: APIRequestContext, seed: TenantSeed = {}): Promise<string> {
  const response = await request.post(`${CONTROL}/tenants`, { data: seed });
  return ((await response.json()) as { slug: string }).slug;
}

export async function seedOrder(request: APIRequestContext, slug: string, number: number): Promise<SeededOrder> {
  const response = await request.post(`${CONTROL}/tenants/${slug}/orders`, { data: { number } });
  return (await response.json()) as SeededOrder;
}

export const transition = (request: APIRequestContext, slug: string, orderId: string, action: string) =>
  request.post(`${CONTROL}/tenants/${slug}/orders/${orderId}/transition`, { data: { action } });

export async function expectAccessible(page: Page) {
  const results = await new AxeBuilder({ page }).analyze();
  const summary = results.violations.map((violation) => ({
    id: violation.id,
    nodes: violation.nodes.slice(0, 4).map((node) => `${node.target.join(" ")}: ${node.failureSummary ?? ""}`),
  }));
  expect(summary).toEqual([]);
}

/** Every journey starts by proving the language and theme of this matrix cell reached the document. */
export async function expectDocument(page: Page, appLocale: Options["appLocale"], theme: Options["theme"]) {
  const html = page.locator("html");
  await expect(html).toHaveAttribute("lang", appLocale);
  await expect(html).toHaveAttribute("dir", appLocale === "ar" ? "rtl" : "ltr");
  await expect(html).toHaveAttribute("data-theme", theme);
  const overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
  expect(overflow).toBeLessThanOrEqual(1);
}

export const test = base.extend<Options & { signalPreferences: void }>({
  appLocale: ["ar", { option: true }],
  theme: ["light", { option: true }],
  signalPreferences: [
    async ({ context, appLocale, theme }, use) => {
      const cookie = { domain: `.${ROOT}`, path: "/", sameSite: "Lax" as const };
      await context.addCookies([
        { name: "qubell-locale", value: appLocale, ...cookie },
        { name: "qubell-theme", value: theme, ...cookie },
      ]);
      await use();
    },
    { auto: true },
  ],
});

export { expect };
