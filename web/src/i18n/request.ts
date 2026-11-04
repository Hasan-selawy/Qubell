import { cookies, headers } from "next/headers";
import { getRequestConfig } from "next-intl/server";
import { defaultLocale, isLocale, LOCALE_COOKIE, type Locale } from "@/shared/config/preferences";
import { fetchBranding } from "@/shared/api/server";

/** The visitor's saved choice wins, then the restaurant's default language, then Arabic. */
async function resolveLocale(): Promise<Locale> {
  const saved = (await cookies()).get(LOCALE_COOKIE)?.value;
  if (isLocale(saved)) return saved;
  const slug = (await headers()).get("x-qubell-tenant");
  const branding = slug ? await fetchBranding(slug) : null;
  if (branding) return branding.defaultLanguage === "En" ? "en" : "ar";
  return defaultLocale;
}

export default getRequestConfig(async () => {
  const locale = await resolveLocale();
  return { locale, messages: (await import(`./messages/${locale}.json`)).default };
});
